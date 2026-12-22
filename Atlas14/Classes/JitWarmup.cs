using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Atlas14.Classes;

// Dalamud loads each plugin into a fresh load context, so after every game start or plugin reload all of Atlas14's
// code is uncompiled, and the first map open compiled it on the framework thread: a trace of the live game measured
// 426 ms of JIT inside a 429 ms first-open hitch (444 methods, most of them Atlas14.Rendering). This compiles the
// plugin's own methods on a low-priority background thread right after load, so the first open finds them ready.
// RuntimeHelpers.PrepareMethod only compiles: it runs no plugin code and no static constructors (see the tests).
internal sealed class JitWarmup : IDisposable {
    internal readonly record struct Result(int Prepared, int Failed, double Milliseconds, bool Cancelled);

    private readonly CancellationTokenSource cancel = new();
    private readonly Thread thread;

    public JitWarmup(IReadOnlyList<Type> types, IReadOnlyList<string> firstNamespaces, Action<Result> finished) {
        thread = new Thread(() => {
            var result = Run(types, firstNamespaces, cancel.Token);
            if (!result.Cancelled)
                finished(result);
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Atlas14 JIT warm-up" };
        thread.Start();
    }

    // Plugin unload: stop between methods and wait, so no plugin code is left running while the rest is torn down.
    public void Dispose() {
        cancel.Cancel();
        thread.Join(TimeSpan.FromSeconds(2));
    }

    internal static IReadOnlyList<Type> TypesOf(Assembly assembly) {
        try {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException partial) {
            return partial.Types.Where(type => type is not null).ToArray()!;
        }
    }

    // Types in the listed namespaces come first, in list order, then everything else.
    internal static IEnumerable<MethodBase> Methods(IEnumerable<Type> types, IReadOnlyList<string> firstNamespaces) {
        int Rank(Type type) {
            var ns = type.Namespace ?? string.Empty;
            for (var i = 0; i < firstNamespaces.Count; i++)
                if (ns == firstNamespaces[i] || ns.StartsWith(firstNamespaces[i] + ".", StringComparison.Ordinal))
                    return i;
            return firstNamespaces.Count;
        }
        const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Instance | BindingFlags.Static;
        foreach (var type in types.Where(type => !type.ContainsGenericParameters).OrderBy(Rank))
            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
                if (Compilable(method))
                    yield return method;
    }

    // Abstract, open generic, P/Invoke and runtime-provided (delegate) methods have no IL of their own to compile.
    private static bool Compilable(MethodBase method) {
        if (method.IsAbstract || method.ContainsGenericParameters)
            return false;
        if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0)
            return false;
        var impl = method.GetMethodImplementationFlags();
        return (impl & MethodImplAttributes.InternalCall) == 0
            && (impl & MethodImplAttributes.CodeTypeMask) == MethodImplAttributes.IL;
    }

    internal static Result Run(IEnumerable<Type> types, IReadOnlyList<string> firstNamespaces, CancellationToken token) {
        var clock = Stopwatch.StartNew();
        int prepared = 0, failed = 0;
        foreach (var method in Methods(types, firstNamespaces)) {
            if (token.IsCancellationRequested)
                return new Result(prepared, failed, clock.Elapsed.TotalMilliseconds, true);
            try {
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
                prepared++;
            }
            catch (Exception) {
                // A method that cannot be compiled ahead (a missing optional dependency, say) simply compiles on
                // first call, as it always did.
                failed++;
            }
        }
        return new Result(prepared, failed, clock.Elapsed.TotalMilliseconds, false);
    }
}

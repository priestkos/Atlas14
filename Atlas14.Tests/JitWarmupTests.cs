using System.Runtime;
using System.Runtime.CompilerServices;
using Atlas14.Classes;
using Xunit;

namespace Atlas14.Tests.WarmupTargets {
    public static class Warm {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int Compute(int value) {
            var total = 0;
            for (var i = 0; i < value; i++)
                total += i * value ^ 7;
            return total;
        }
    }

    public static class Cold {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int Compute(int value) {
            var total = 0;
            for (var i = 0; i < value; i++)
                total += i * value ^ 11;
            return total;
        }
    }

    public static class CctorFlag {
        public static bool Ran;
    }

    public class HasCctor {
        public static readonly int Value = Set();
        private static int Set() {
            CctorFlag.Ran = true;
            return 5;
        }
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static int Read() => Value + 1;
        public int Instance() => Value * 2;
    }

    public abstract class Shapes<T> {
        public abstract int Area();
        public T? Item;
        public static U Echo<U>(U value) => value;
    }

    public delegate int Callback(int value);
}

namespace Atlas14.Tests.WarmupOrder {
    public static class First { public static void A() { } }
}

namespace Atlas14.Tests {
    public class JitWarmupTests {
        private static readonly string[] None = [];

        [Fact]
        public void APreparedMethodIsNotCompiledAgainOnItsFirstCall() {
            var result = JitWarmup.Run([typeof(WarmupTargets.Warm)], None, CancellationToken.None);
            Assert.False(result.Cancelled);
            Assert.True(result.Prepared >= 1);

            // Control: the same method shape, not prepared, does compile on this thread when first called.
            var before = JitInfo.GetCompiledMethodCount(currentThread: true);
            WarmupTargets.Cold.Compute(9);
            var cold = JitInfo.GetCompiledMethodCount(currentThread: true) - before;

            before = JitInfo.GetCompiledMethodCount(currentThread: true);
            WarmupTargets.Warm.Compute(9);
            var warm = JitInfo.GetCompiledMethodCount(currentThread: true) - before;

            Assert.True(cold >= 1, $"control compiled {cold} methods");
            Assert.Equal(0, warm);
        }

        [Fact]
        public void RunsNoStaticConstructor() {
            var result = JitWarmup.Run([typeof(WarmupTargets.HasCctor)], None, CancellationToken.None);
            Assert.True(result.Prepared >= 3, $"prepared {result.Prepared}");
            Assert.False(WarmupTargets.CctorFlag.Ran);
        }

        [Fact]
        public void SkipsWhatHasNoCodeOfItsOwn() {
            var methods = JitWarmup.Methods(
                [typeof(WarmupTargets.Shapes<>), typeof(WarmupTargets.Callback)], None).ToList();
            // Open generic type, and a delegate (its constructor, Invoke and BeginInvoke are runtime-provided).
            Assert.Empty(methods);
        }

        [Fact]
        public void TheWholeTestAssemblyPreparesWithoutThrowing() {
            // The warm/cold targets stay out, so the first-call control above still finds Cold uncompiled.
            var types = JitWarmup.TypesOf(typeof(JitWarmupTests).Assembly)
                .Where(type => type.Namespace != typeof(WarmupTargets.Cold).Namespace).ToList();
            var result = JitWarmup.Run(types, None, CancellationToken.None);
            Assert.True(result.Prepared > 100, $"prepared {result.Prepared}, failed {result.Failed}");
        }

        [Fact]
        public void ListedNamespacesComeFirst() {
            var methods = JitWarmup.Methods(
                [typeof(WarmupTargets.Warm), typeof(WarmupOrder.First), typeof(WarmupTargets.Cold)],
                ["Atlas14.Tests.WarmupOrder"]).ToList();
            Assert.Equal(typeof(WarmupOrder.First), methods[0].DeclaringType);
        }

        [Fact]
        public void StopsWhenCancelled() {
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();
            var result = JitWarmup.Run([typeof(WarmupTargets.Cold)], None, cancel.Token);
            Assert.True(result.Cancelled);
            Assert.Equal(0, result.Prepared);
        }
    }
}

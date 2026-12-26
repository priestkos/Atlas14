using Atlas14.Controllers;
using System.Numerics;

var checks = 0;
void Check(bool ok, string name) {
    if (!ok) throw new Exception(name);
    checks++;
}
var flag = new MtrFlag(10, 20, new(30, 40));
using var preview = new MtrPreview();
Check(!preview.Active, "off by default");
Vector3[] route = [new(8, 9, 10), new(30, 11, 40)];
var calls = 0;
preview.Start(flag, 100, token => { calls++; return Task.FromResult(route); });
for (var i = 0; i < 100; i++) preview.Update(flag, 100 + i);
Check(calls == 1, "one calculation per command");
Check(preview.Points.SequenceEqual(route), "provider points only, in order");
foreach (var changed in new MtrFlag?[] { null, flag with { Map = 21 }, flag with { Territory = 11 }, flag with { World = default } }) {
    preview.Start(flag, 100, _ => Task.FromResult(route));
    preview.Update(flag, 101);
    preview.Update(changed, 102);
    Check(!preview.Active && preview.Points.Length == 0, $"stale: {changed}");
}
var late = new TaskCompletionSource<Vector3[]>();
CancellationToken old = default;
preview.Start(flag, 0, token => { old = token; return late.Task; });
preview.Update(flag, 10000);
Check(old.IsCancellationRequested && !preview.Active, "query timeout");
preview.Start(flag, 20000, _ => Task.FromResult(route));
late.SetResult([Vector3.Zero, Vector3.One]);
preview.Update(flag, 20001);
Check(preview.Points.SequenceEqual(route), "late result ignored");
preview.Update(flag, 50000);
Check(!preview.Active && preview.Points.Length == 0, "expired");
foreach (var bad in new Vector3[][] { [], [Vector3.One], [new(float.NaN), Vector3.Zero], new Vector3[4097] }) {
    preview.Start(flag, 0, _ => Task.FromResult(bad));
    preview.Update(flag, 1);
    Check(!preview.Active && preview.Points.Length == 0, "invalid geometry");
}
preview.Start(flag, 0, _ => Task.FromException<Vector3[]>(new Exception()));
preview.Update(flag, 1);
Check(!preview.Active, "provider fault");
preview.Start(flag, 0, _ => throw new Exception());
Check(!preview.Active, "provider unavailable");
foreach (var invalid in new[] { flag with { Map = 0 }, flag with { Territory = 0 }, flag with { World = new(float.NaN) } }) {
    preview.Start(invalid, 0, _ => { calls++; return Task.FromResult(route); });
    Check(!preview.Active && calls == 1, "invalid flag must not query");
}
Console.WriteLine($"{checks} checks passed");

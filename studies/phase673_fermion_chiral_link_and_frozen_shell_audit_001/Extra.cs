using System.Numerics;
using P665;
using P666;

namespace P673;

/// <summary>Labelled MODULAR cross-checks at momenta with all fourteen components non-zero (no block structure is left).</summary>
public static class Extra
{
    public static void Run(Ctx ctx, Dictionary<string, object> tables)
    {
        var rep = ctx.Rep; var r = Ctx.Default();
        var p = new long[] { 3, 1, -2, 5, 1, 4, 2, -1, 4, 1, 1, -3, 2, 1 };
        var jobs = new (string name, Func<long[]> build)[]
        {
            ("symbol", () => Op.Symbol(r, p)),
            ("chiral s = +1, eps_C = +1", () => Op.Add(Op.Symbol(r, p), Op.Zeroth(r, r.ChiralLink(Ctx.Tau, 1), 1))),
            ("chiral, fourteen distinct coefficients, s = -1, eps_C = -1", () => Op.Add(Op.Symbol(r, p), Op.Zeroth(r, r.ChiralLink(PartD.TauDistinct, -1), -1))),
        };
        var primes = new ulong[] { Mod.Primes[0], Mod.Primes[1] };
        var res = new ulong[jobs.Length * 2];
        Parallel.For(0, jobs.Length * 2, ctx.PO, k =>
        {
            var m = jobs[k / 2].build(); ulong pr = primes[k % 2]; var a = new ulong[m.Length];
            for (int i = 0; i < m.Length; i++) a[i] = Mod.Of(m[i], pr);
            res[k] = Mod.Det(a, Op.NV, pr);
        });
        BigInteger pp = Ctx.Dot(p); var c = BigInteger.Pow(144, 64);
        var claims = new[] { c * BigInteger.Pow(pp, 960), PartD.Closed(Ctx.Tau, p), PartD.Closed(PartD.TauDistinct, p) };
        bool ok = true; var det = new List<string>();
        for (int k = 0; k < res.Length; k++) { bool same = res[k] == Mod.Of(claims[k / 2], primes[k % 2]); ok &= same; det.Add($"{jobs[k / 2].name} mod {primes[k % 2]}: {same}"); }
        rep.Check("X1-modular-cross-check-at-full-support-momentum", ok,
            $"MODULAR, labelled, enters no verdict beyond agreement: at P = ({string.Join(",", p)}) (all fourteen components non-zero, P.P = {pp}; no block structure) the determinant of the full 1920-dimensional matrix modulo two 31-bit primes equals the closed forms of C2, D2 and D5 reduced modulo the same primes: " + string.Join("; ", det)
            + ". For the two-valued coefficients the closed form is PROVED for this momentum by D3; for fourteen distinct coefficients this is the only evidence at full support.");
    }
}

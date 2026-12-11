#!/usr/bin/env python3
"""x671 M4: structure of the differential-algebraic system of the diagonal block D_l in one sector (as x668/s5_struct.py):
 (a) N = rank A_nu (mod P1 and P2; made exact by a verified rational kernel of complementary dimension), rank B;
 (b) exact kernel of A_nu and the compressions of B and of C_s to it (exact: int64 with an a-priori bound);
 (c) index-1: rank of the compression of (H - cG) to ker A_nu at rational c (mod P1, P2);
 (d) K1/I1: rank of the full pencil at rational points (mod P1, P2).
usage: m4_struct.py side eps l sector [quick]"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np
import geo, seclib, sl
from geo import P1, P2
t0 = time.time(); side = sys.argv[1]; eps = int(sys.argv[2]); l = int(sys.argv[3]); s_ = int(sys.argv[4]); quick = len(sys.argv) > 5
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = sl.Sec2(side, eps, l, s_); E, O = S.E, S.O; ne, no = len(E), len(O)
Aeo = S.An[np.ix_(E, O)]; Beo = S.Bn[np.ix_(E, O)]; Ceo = S.Csn[np.ix_(E, O)]
rA = [geo.rank_modp(Aeo, p) for p in (P1, P2)]; rB = [geo.rank_modp(Beo, p) for p in (P1, P2)]
P('=== x671 M4 sector %s : dim %d (Clifford even %d, odd %d)' % (S.name, S.n, ne, no))
P('    (a) rank A_nu = 2 x %s (mod P1, P2) -> N = %d ; rank B = 2 x %s   (%.0fs)' % (rA, 2 * rA[0], rB, time.time() - t0))
N = 2 * rA[0]
if quick:
    open('out_m4_struct_%s_eps%d_l%d_sec%d_quick.txt' % (side, eps, l, s_), 'w').write('\n'.join(out) + '\n'); sys.exit()
def exact_kernel(M):
    b1, piv1 = geo.nullspace_modp(M, P1); b2, piv2 = geo.nullspace_modp(M, P2)
    if piv1 != piv2: return None, 'pivot mismatch'
    Z = np.zeros(b1.shape, dtype=np.int64)
    for i in range(b1.shape[0]):
        nz = np.nonzero(b1[i])[0]; fr = []
        for j in nz:
            q = geo.ratrec(int(b1[i, j]), P1)
            if q is None or (q.numerator % P2) * pow(q.denominator, P2 - 2, P2) % P2 != int(b2[i, j]): return None, 'reconstruction failed'
            fr.append(q)
        if np.count_nonzero(b2[i]) != len(nz): return None, 'support mismatch'
        d = 1
        for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
        vals = [int(z * d) for z in fr]
        if max(abs(v) for v in vals) > 2 ** 40: return None, 'entries too large'
        Z[i, nz] = vals
    # exact verification M Z^t = 0 (int64 with bound)
    bound = (np.abs(M).astype(np.float64) @ np.abs(Z.T).astype(np.float64)).max() if Z.size else 0.0
    if bound >= 2.0 ** 62: return None, 'bound'
    if (M @ Z.T).any(): return None, 'verification failed'
    return Z.T.copy(), 'ok'
Zo, st1 = exact_kernel(Aeo); Ze, st2 = exact_kernel(Aeo.T.copy())
P('    (b) exact kernel of A_nu: %s / %s  (%.0fs)' % (st1, st2, time.time() - t0))
if Zo is not None and Ze is not None:
    P('        dims even %d + odd %d = %d ; n - N = %d ; equal: %s  => rank A_nu = %d EXACT ; max |entry| %d' % (Ze.shape[1], Zo.shape[1], Ze.shape[1] + Zo.shape[1], S.n - N, Ze.shape[1] + Zo.shape[1] == S.n - N, N, max(np.abs(Ze).max(), np.abs(Zo).max())))
    def comp(X):
        b1 = (np.abs(Ze.T).astype(np.float64) @ np.abs(X).astype(np.float64)); b2 = (b1 @ np.abs(Zo).astype(np.float64)).max()
        assert b1.max() < 2.0 ** 62 and b2 < 2.0 ** 62, 'bound'
        return (Ze.T @ X) @ Zo
    Bzz = comp(Beo); Czz = comp(Ceo)
    P('        compression of B   to ker A_nu vanishes identically (exact): %s (nonzero %d of %d)' % (not Bzz.any(), np.count_nonzero(Bzz), Bzz.size))
    P('        compression of C_s to ker A_nu vanishes identically (exact): %s (nonzero %d of %d)' % (not Czz.any(), np.count_nonzero(Czz), Czz.size))
    AIzz = comp(S.AIn[np.ix_(E, O)])
    P('        compression of A_I to ker A_nu vanishes identically (exact): %s' % (not AIzz.any()))
    # (c) index 1
    res = []
    for x0 in (Fr(1, 10), Fr(2)):
        c = S.cval(x0 * x0); rr = []
        for p in (P1, P2):
            cm = seclib.frac_mod(c, p); i3 = pow(3, p - 2, p); tot = 0
            for ix, Z in ((E, Ze), (O, Zo)):
                M = ((S.Hn[np.ix_(ix, ix)] % p) * i3 - (S.G[np.ix_(ix, ix)] % p) * cm) % p
                Zm = Z % p
                tot += geo.rank_modp(geo.mm_modp(geo.mm_modp(Zm.T.copy(), M, p), Zm, p), p)
            rr.append(tot)
        res.append((str(x0), rr))
    P('    (c) rank of the compression of (H - cG) to ker A_nu (dim %d) at x0 = 1/10, 2 (mod P1, P2): %s -> index 1: %s' % (S.n - N, res, all(r == S.n - N for _, rr in res for r in rr)))
    np.savez_compressed('kerA_%s_eps%d_l%d_sec%d.npz' % (side, eps, l, s_), Ze=Ze, Zo=Zo)
ranks = []
for (st, sgt, om, x0), primes in (((Fr(3, 7), Fr(2, 5), Fr(5, 3), Fr(1, 10)), (P1, P2)), ((Fr(-11, 4), Fr(1, 3), Fr(7, 2), Fr(2)), (P1,))):
    rr = []
    for p in primes:
        c = S.cval(x0 * x0)
        F0 = S.pencil_modp(p, seclib.frac_mod(st, p), seclib.frac_mod(sgt, p), 0, seclib.frac_mod(x0, p), seclib.frac_mod(c, p))
        F = seclib.real_form(S, F0, seclib.frac_mod(om, p) * pow(S.Bd, p - 2, p) % p, p)
        rr.append(geo.rank_modp(F, p))
    ranks.append(((str(st), str(sgt), str(om), str(x0)), rr))
P('    (d) I1: rank of the full pencil P(s~, sig~, om; x0) at rational points (mod primes), dim %d: %s -> generic kernel %d   (%.0fs)' % (S.n, ranks, S.n - max(max(r[1]) for r in ranks), time.time() - t0))
open('out_m4_struct_%s_eps%d_l%d_sec%d.txt' % (side, eps, l, s_), 'w').write('\n'.join(out) + '\n')

#!/usr/bin/env python3
"""VERIFIER 682 item 2: degree-parity selection rules on ALL 216 invariants and the whole trilinear tensor (both parts), table-free integers."""
import sys
sys.dont_write_bytecode = True
import numpy as np
import lib682v as L
S = L.Sys(verbose=True); n = S.n; W = S.W
cd = S.cdeg; mdeg = [m['deg'] for m in S.meta]
print('Clifford degree content per invariant: number with a single Clifford degree %d of %d ; with single PARITY %d of %d' % (sum(len(c) == 1 for c in cd), n, sum(len(set(x % 2 for x in c)) == 1 for c in cd), n))
print('meta deg - Clifford degree (set over invariants with single degree):', sorted(set(mdeg[i] - cd[i][0] for i in range(n) if len(cd[i]) == 1)))
eps = np.array([(-1) ** (c[0] % 2) for c in cd]); epsm = np.array([(-1) ** (x % 2) for x in mdeg])
print('eps from Clifford parity equals eps from meta deg:', bool((eps == epsm).all()) or ('NO; equal up to overall sign: %s' % bool((eps == -epsm).all())))
same = np.equal.outer(eps, eps)
def rule(X, want_same, nm):
    nz = X != 0; bad = int((nz & (same != want_same)).sum())
    print('  %-10s non-zero entries %8d ; violating "%s parity" : %d' % (nm, int(nz.sum()), 'equal' if want_same else 'opposite', bad)); return bad
rule(S.Pn, True, 'P'); rule(S.PD0n, False, 'P D (E3A)'); rule(S.PDOn, False, 'P D (Top^)')
print('  P c: non-zero on even-parity invariants: E3A %d, Top^ %d ; non-zero entries %d, %d' % (int(((S.Pc0n != 0) & (eps == 1)).sum()), int(((S.PcOn != 0) & (eps == 1)).sum()), int((S.Pc0n != 0).sum()), int((S.PcOn != 0).sum())))
par = (1 - eps) // 2
tot = (par[:, None, None] + par[None, :, None] + par[None, None, :]) % 2
for nm, H in (('E3A', S.H0n), ('Top^', S.HOn)):
    nz = H != 0
    print('  cubic tensor %s on ALL 216^3: non-zero %d ; with even total parity (violations): %d ; restricted to direction m in W: non-zero %d violations %d' % (nm, int(nz.sum()), int((nz & (tot == 0)).sum()), int(nz[W].sum()), int((nz[W] & (tot[W] == 0)).sum())))
# closedness of W under G: P G for T in W supported on W ?
notW = [i for i in range(n) if i not in W]
print('closedness of W: max |Pc| off W: %g %g ; max |PD[offW, W]| %g %g ; max |Theta_m[offW, W2]| (m, W2 in W) %g %g ; max |P[offW, W]| %g' % (
    np.abs(S.Pc0n[notW]).max(), np.abs(S.PcOn[notW]).max(), np.abs(S.PD0n[np.ix_(notW, W)]).max(), np.abs(S.PDOn[np.ix_(notW, W)]).max(),
    np.abs(S.H0n[np.ix_(W, notW, W)]).max(), np.abs(S.HOn[np.ix_(W, notW, W)]).max(), np.abs(S.Pn[np.ix_(notW, W)]).max()))
print('parities of the stable coordinates: odd %d even %d' % (int((eps[W] == -1).sum()), int((eps[W] == 1).sum())))
# numerical statement at random T in ALL 216 directions, random r
rng = np.random.default_rng(5)
for r in (0.0, 0.5, 2.0, 3.0, -1.7):
    T = rng.normal(size=n); kap = rng.normal(); Tp = eps * T
    K = S.K0f(T, kap, r); Kp = S.K0f(Tp, -kap, r); A = S.Anf(r)
    g1 = S.PGf(T, kap, r); g2 = S.PGf(Tp, -kap, r)
    print('  r = %5.2f, random T on all 216: |K0(alpha T,-kappa) + eps K0 eps| / |K0| = %.2e ; |eps A eps + A| / |A| = %.2e ; |PG(alpha T,-kappa) + eps PG(T,kappa)| / |PG| = %.2e' % (
        r, np.abs(Kp + eps[:, None] * K * eps[None, :]).max() / np.abs(K).max(), np.abs(eps[:, None] * A * eps[None, :] + A).max() / np.abs(A).max(), np.abs(g2 + eps * g1).max() / np.abs(g1).max()))
# does eps preserve the blocks and the kernel of the antisymmetric part on each block ?
for nm, ix in S.named_blocks().items():
    for r in (0.0, 0.5, 2.0, 3.0):
        Ab = S.Anf(r)[np.ix_(ix, ix)]; u, s, vt = np.linalg.svd(Ab); rk = int((s > 1e-9 * s[0]).sum()); Z = vt[rk:].T; e = eps[ix]
        # eps Z inside span Z ?
        res = np.abs((e[:, None] * Z) - Z @ (Z.T @ (e[:, None] * Z))).max()
        print('  block %-4s r %.1f: rank antisym %d, kernel dim %d ; |eps Z - proj_Z(eps Z)| = %.1e ; parity content of block: odd %d even %d ; kernel: odd-supported dim %d, even-supported dim %d' % (
            nm, r, rk, len(ix) - rk, res, int((e == -1).sum()), int((e == 1).sum()),
            int(round(np.trace(Z.T @ (Z * (e[:, None] == -1))))), int(round(np.trace(Z.T @ (Z * (e[:, None] == 1)))))))

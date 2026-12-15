#!/usr/bin/env python3
"""x682: check of the grade symmetry (FLOAT): with eps = (-1)^degree on a block, -eps K0(T_odd, T_even, kappa) eps = K0(-T_odd, T_even, -kappa) and eps PA eps = -PA,
so the index of every block is REVERSED under (T_odd, T_even, kappa) -> (-T_odd, T_even, -kappa); and G transforms as G(-T_odd, T_even, -kappa) = eps_W' G ?  (tested numerically)."""
import numpy as np, lib682
for r in (0, 0.5, 2, 3):
    F = lib682.Fam(r); rng = np.random.default_rng(5); dW = F.deg[F.piv]; sgn = np.where(dW % 2 == 1, -1.0, 1.0); dev = 0; rev = 0; tot = 0; gdev = []
    for trial in range(20):
        T = F.B[2]['sc'] * rng.normal(size=59); kap = rng.normal() * 3; T2 = sgn * T
        for b in range(4):
            eps = np.where(F.deg[F.B[b]['ix']] % 2 == 1, -1.0, 1.0); K1 = F.K(b, T, kap); K2 = F.K(b, T2, -kap)
            dev = max(dev, np.abs(K2 + eps[:, None] * K1 * eps[None, :]).max() / np.abs(K1).max()); i1 = F.index(b, T, kap)[0]; i2 = F.index(b, T2, -kap)[0]; tot += 1; rev += (i1 == i2[::-1])
        G1 = F.G(T, kap); G2 = F.G(T2, -kap); gdev.append(min(np.abs(G2 - s_ * sgn * G1).max() for s_ in (1, -1)) / np.abs(G1).max())
    epsA = max(np.abs(F.B[b]['A'] + np.where(F.deg[F.B[b]['ix']] % 2 == 1, -1.0, 1.0)[:, None] * F.B[b]['A'] * np.where(F.deg[F.B[b]['ix']] % 2 == 1, -1.0, 1.0)[None, :]).max() for b in range(4))
    print('r %g: max rel dev of K0(-T_odd,T_even,-kappa) + eps K0 eps: %.1e ; eps PA eps + PA: %.1e ; index reversed in %d of %d ; G covariance dev (best sign) max %.2e' % (r, dev, epsA, rev, tot, max(gdev)))

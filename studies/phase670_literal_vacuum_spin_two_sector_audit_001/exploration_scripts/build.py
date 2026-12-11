"""x668 shared builders: Clifford operators on V for a geometry (side 'T' or 'S') and sign eps, in the scaled integer frame."""
import math, time, sys
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo
from cl import NAX, NM, DIM, POP, JJ


class Ops:
    def __init__(self, side, eps, need_all_S=False, verbose=True):
        t0 = time.time()
        self.side = side; self.eps = eps
        self.G = geo.Geom(side); g = self.G.g; self.g = g
        self.C = cl.Cl(g, eps)
        self.Nt = self.C.N_tilde(); self.Npt = self.C.Np_tilde()
        axes = range(14) if need_all_S else (0, 1, 2, 3, 6, 8, 9, 12, 13)
        self.St = {c: self.C.S_tilde(c) for c in axes}
        self.Lam = []          # (sparse rho(Lambda(e_m)) scaled, denominator), m = 0..3
        for m in range(4):
            Ai, D = geo.int_scaled(self.G.Lam[m]); self.Lam.append((geo.rho_sparse(Ai), D))
        self.K = []            # six isotropy generators, order 01,02,03,12,13,23
        for k in range(6):
            Ai, D = geo.int_scaled(self.G.K[k]); self.K.append((geo.rho_sparse(Ai), D))
        pn = self.C.pnorm_u
        assert max(abs(int(x)) for x in pn) < 2 ** 40
        self.pn = pn.astype(np.int64)
        self.Dp = sp.diags(np.tile(self.pn, NAX), dtype=np.int64, format='csr')
        self.Gup = sp.diags(self.C.G_up('u').astype(np.int64), dtype=np.int64, format='csr')
        if verbose: print('  [Ops %s eps=%+d built in %.1fs; Gram %s]' % (side, eps, time.time() - t0, g)); sys.stdout.flush()

    # sigma(theta^c) as a "tilde" map (upper -> lower components) is (1/g_c) St[c]
    def sigma_tilde(self, cov):
        """cov: list of 14 Fractions (components on theta^c). returns (sparse int matrix, denominator)."""
        terms = [(c, Fr(cov[c]) / self.g[c]) for c in range(14) if cov[c] != 0]
        D = 1
        for c, f in terms: D = D * f.denominator // math.gcd(D, f.denominator)
        M = None
        for c, f in terms:
            part = self.St[c] * int(f * D)
            M = part if M is None else M + part
        return M.tocsr(), D


def safe_form(Tt, D, X, T):
    """exact integer bilinear form T^t D X T with an overflow guard (float shadow computation)."""
    Y = X @ T
    Z = D @ Y
    B = (Tt @ Z)
    # overflow guard: bound via absolute values in float
    Ya = abs(X).astype(np.float64) @ abs(T).astype(np.float64)
    Za = abs(D).astype(np.float64) @ Ya
    Ba = abs(Tt).astype(np.float64) @ Za
    mx = Ba.max() if Ba.nnz else 0.0
    assert mx < 2.0 ** 62, 'int64 overflow risk: bound %.3g' % mx
    return np.asarray(B.toarray(), dtype=np.int64)


def smul(M, f):
    """int64 matrix times python int with overflow guard"""
    f = int(f)
    mx = int(np.abs(M).max()) if M.size else 0
    assert mx * abs(f) < 2 ** 62, 'int64 overflow risk in smul'
    return M * np.int64(f)

"""VERIFIER 682 fast float layer on top of lib682v (table-free). Stable subspace W (59), unknowns x = (T, kappa, r).
G(T,kappa,r) = c0 + r cO + (D0 + r DO) T + (Q0 + r QO)(T,T) + kappa T    (coordinates of G on W: G = P_WW^-1 (P G)_W)
Block b: K_b = sPD0 + r sPDO + kappa P_b + sum_a T_a (Th0_a + r ThO_a)[b,b] ; A_b(r) = A0 + r AO.
Equilibration for eigenvalue MARGINS only: basis rescaled by |P_ii|^-1/2 (inertia unaffected)."""
import numpy as np
import lib682v as L

class Fast:
    def __init__(self, S=None):
        S = S or L.Sys(verbose=False); self.S = S; W = self.W = S.W; self.m = len(W)
        PW = S.P[np.ix_(W, W)]; self.PW = PW; inv = np.linalg.inv(PW)
        self.c0 = inv @ S.Pc0[W]; self.cO = inv @ S.PcO[W]
        self.D0 = inv @ S.PD0[np.ix_(W, W)]; self.DO = inv @ S.PDO[np.ix_(W, W)]
        # (PG)_i = 1/2 sum_ab T_a Th_a[i,b] T_b
        self.Q0 = 0.5 * np.einsum('ki,aib->kab', inv, S.Th0[np.ix_(W, W, W)]); self.QO = 0.5 * np.einsum('ki,aib->kab', inv, S.ThO[np.ix_(W, W, W)])
        self.gs = np.sqrt(np.abs(np.diag(PW)))               # residual scaling sqrt|P_kk|
        self.blocks = S.named_blocks(); self.B = {}
        for nm, ix in self.blocks.items():
            sc = 1.0 / np.sqrt(np.abs(np.diag(S.P)[ix])); o = np.outer(sc, sc)
            sy = lambda X: (X + X.T) / 2
            d = dict(ix=ix, sc=sc,
                     P=S.P[np.ix_(ix, ix)] * o, K0=sy(S.PD0[np.ix_(ix, ix)]) * o, KO=sy(S.PDO[np.ix_(ix, ix)]) * o,
                     A0=(S.PD0[np.ix_(ix, ix)] - S.PD0[np.ix_(ix, ix)].T) / 2 * o, AO=(S.PDO[np.ix_(ix, ix)] - S.PDO[np.ix_(ix, ix)].T) / 2 * o,
                     Th0=S.Th0[np.ix_(W, ix, ix)] * o[None], ThO=S.ThO[np.ix_(W, ix, ix)] * o[None])
            self.B[nm] = d
        self._zc = {}
    # ----- equations -----
    def G(self, T, kap, r):
        return self.c0 + r * self.cO + (self.D0 + r * self.DO) @ T + np.einsum('kab,a,b->k', self.Q0 + r * self.QO, T, T) + kap * T
    def J(self, T, kap, r):
        Q = self.Q0 + r * self.QO
        return self.D0 + r * self.DO + np.einsum('kab,a->kb', Q, T) + np.einsum('kab,b->ka', Q, T) + kap * np.eye(self.m)
    def Gr(self, T): return self.cO + self.DO @ T + np.einsum('kab,a,b->k', self.QO, T, T)
    # ----- blocks -----
    def K(self, nm, T, kap, r):
        d = self.B[nm]; return d['K0'] + r * d['KO'] + kap * d['P'] + np.tensordot(T, d['Th0'] + r * d['ThO'], axes=(0, 0))
    def dK(self, nm, r):
        """list of dK/dT_a (59, n, n) and dK/dkappa"""
        d = self.B[nm]; return d['Th0'] + r * d['ThO'], d['P']
    def Z(self, nm, r):
        key = (nm, float(r))
        if key not in self._zc:
            d = self.B[nm]; A = d['A0'] + r * d['AO']; u, s, vt = np.linalg.svd(A); rk = int((s > 1e-9 * s[0]).sum())
            if len(self._zc) > 4000: self._zc.clear()
            self._zc[key] = (vt[rk:].T.copy(), vt[:rk].T.copy(), rk)
        return self._zc[key]
    def index(self, nm, T, kap, r):
        """returns dict: inK, inZ, index, eK (sorted eigenvalues, equilibrated), eZ, rank"""
        Kb = self.K(nm, T, kap, r); Z, Y, rk = self.Z(nm, r)
        eK, vK = np.linalg.eigh(Kb); KZ = Z.T @ Kb @ Z; eZ, vZ = np.linalg.eigh(KZ)
        inK = (int((eK > 0).sum()), int((eK < 0).sum())); inZ = (int((eZ > 0).sum()), int((eZ < 0).sum()))
        return dict(inK=inK, inZ=inZ, index=(inK[0] - inZ[0], inK[1] - inZ[1]), eK=eK, vK=vK, eZ=eZ, vZ=Z @ vZ, rank=rk,
                    mK=float(np.abs(eK).min()), mZ=float(np.abs(eZ).min()))
    def all_index(self, T, kap, r):
        return {nm: self.index(nm, T, kap, r) for nm in ('p,P-', 'p,P+', 'k,P+', 'k,P-')}
    def fmt(self, T, kap, r):
        a = self.all_index(T, kap, r)
        return ' '.join('%s:%s[K%s Z%s m%.1e/%.1e]' % (nm, v['index'], v['inK'], v['inZ'], v['mK'], v['mZ']) for nm, v in a.items())
    def newton(self, T, kap, r, it=60, tol=1e-13):
        for _ in range(it):
            dT = np.linalg.solve(self.J(T, kap, r), self.G(T, kap, r)); T = T - dT
            if np.abs(dT).max() < tol * (1 + np.abs(T).max()): return T, True
        return T, False

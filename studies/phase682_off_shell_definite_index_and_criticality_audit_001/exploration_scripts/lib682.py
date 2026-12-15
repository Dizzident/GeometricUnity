"""x682 float library. INHERITED: verifier's lib681.Member (route-B tables member_{0_1,1_2,2_1}.pkl from x680), stable-subspace index list wIndexG.
OWN: affine-in-r interpolation of the tables, per-block float tensors, index via two routes."""
import sys, json, pickle, os, numpy as np
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/681')
import lib681
HERE = '/tmp/claude-1000/s/072839315055/scratchpad/x682/'
piv = json.load(open(lib681.G679))['wIndexG']
def base():
    f = HERE + 'base_float.npz'
    if not os.path.exists(f):
        M0 = lib681.Member('0_1'); M2 = lib681.Member('2_1'); Mh = lib681.Member('1_2')
        d = {}
        for nm, M in (('0', M0), ('2', M2), ('h', Mh)):
            d['c' + nm] = M.cf; d['D' + nm] = M.Df; d['Q' + nm] = M.Qf; d['A' + nm] = M.AIf
        d['P'] = M0.Pf; d['blk'] = np.array(M0.blk); d['deg'] = np.array(M0.deg)
        assert np.abs(M0.Pf - M2.Pf).max() == 0 and M0.blk == M2.blk
        np.savez(f, **d)
    return np.load(f)
class Fam:
    """member r (float): everything affine in r: X(r) = X0 + (r/2)(X2 - X0)"""
    def __init__(self, r, equil=True):
        B = base(); self.r = r; t = r / 2.0
        self.c = B['c0'] + t * (B['c2'] - B['c0']); self.D = B['D0'] + t * (B['D2'] - B['D0'])
        self.Q = B['Q0'] + t * (B['Q2'] - B['Q0']); self.AI = B['A0'] + t * (B['A2'] - B['A0'])
        self.P = B['P']; self.blk = B['blk']; self.deg = B['deg']; self.n = 216; self.piv = np.array(piv); m = self.m = len(piv)
        PD = self.P @ self.D; self.PA = self.P @ self.AI
        self.R = (PD + PD.T) / 2
        Th = np.einsum('ik,kjm->mij', self.P, 2 * self.Q[:, :, self.piv])       # Theta_m = P dQ(b_m)
        self.asymTh = np.abs(Th - Th.transpose(0, 2, 1)).max(); self.Th = (Th + Th.transpose(0, 2, 1)) / 2
        self.asymPA = np.abs(self.PA + self.PA.T).max()
        self.ix = [np.where(self.blk == b)[0] for b in range(4)]
        self.cW = self.c[self.piv]; self.DW = self.D[np.ix_(self.piv, self.piv)]; self.QW = self.Q[np.ix_(self.piv, self.piv, self.piv)]
        self.B = []
        for b in range(4):
            ix = self.ix[b]; g = np.ix_(ix, ix)
            # diagonal equilibration (a congruence: inertias and the index are unchanged)
            sc = 1 / np.sqrt(np.abs(np.diag(self.P[g])) + 1e-300) if equil else np.ones(len(ix)); SS = np.outer(sc, sc)
            Ab = self.PA[g] * SS; u, s, vt = np.linalg.svd(Ab); rk = int((s > 1e-9 * s[0]).sum())
            self.B.append(dict(ix=ix, n=len(ix), sc=sc, R=self.R[g] * SS, P=self.P[g] * SS, Th=self.Th[:, ix][:, :, ix] * SS, A=Ab, rk=rk, Z=vt[rk:].T, Y=vt[:rk].T, sgap=(s[rk - 1] / s[0], (s[rk] / s[0]) if rk < len(s) else 0.0)))
    def K(self, b, T, kap):
        B = self.B[b]; return B['R'] + kap * B['P'] + np.tensordot(T, B['Th'], 1)
    def index(self, b, T, kap):
        """route 1: inertia(K) - inertia(Z^t K Z). returns (index+, index-), min|eig K|, min|eig KZ|"""
        B = self.B[b]; K = self.K(b, T, kap); e = np.linalg.eigvalsh(K); ez = np.linalg.eigvalsh(B['Z'].T @ K @ B['Z'])
        return (int((e > 0).sum() - (ez > 0).sum()), int((e < 0).sum() - (ez < 0).sum())), np.abs(e).min(), np.abs(ez).min()
    def index2(self, b, T, kap):
        """route 2: inertia of Y^t K^-1 Y, Y = range(PA_b)"""
        B = self.B[b]; K = self.K(b, T, kap)
        try: e = np.linalg.eigvalsh(B['Y'].T @ np.linalg.solve(K, B['Y']))
        except np.linalg.LinAlgError: return None, None
        return (int((e > 0).sum()), int((e < 0).sum())), e
    def G(self, T, kap):
        return self.cW + self.DW @ T + np.einsum('kil,i,l->k', self.QW, T, T) + kap * T
    def J(self, T, kap):
        return self.DW + 2 * np.einsum('kil,l->ki', self.QW, T) + kap * np.eye(self.m)

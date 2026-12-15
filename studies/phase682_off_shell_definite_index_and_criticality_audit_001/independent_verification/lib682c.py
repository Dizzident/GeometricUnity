"""VERIFIER 682 item 4 helpers: chamber constraints (sorted eigenvalues of K_b and of its kernel compression), gradients, KKT check."""
import numpy as np, scipy.optimize as so
import lib682f

class Chamber:
    """chamber of block nm: number of negative eigenvalues of K_b = nK, of the kernel compression = nZ (index = (nb-nK-(kz-nZ), nK-nZ)).
    constraints c(x) >= 0 :  -eK[nK-1], eK[nK], -eZ[nZ-1], eZ[nZ]  (sorted ascending), each minus margin."""
    def __init__(self, F, nm, nK, nZ, vary_r=True):
        self.F = F; self.nm = nm; self.nK = nK; self.nZ = nZ; self.vary_r = vary_r; self.m = F.m
    def unpack(self, x):
        return x[:self.m], x[self.m], (x[self.m + 1] if self.vary_r else self.r_fixed)
    def cons(self, x, grad=True):
        F = self.F; T, kap, r = self.unpack(x); a = F.index(self.nm, T, kap, r)
        eK, vK, eZ, vZ = a['eK'], a['vK'], a['eZ'], a['vZ']; nb = len(eK); kz = len(eZ)
        items = []
        if self.nK >= 1: items.append((-1, 'K', self.nK - 1))
        if self.nK < nb: items.append((+1, 'K', self.nK))
        if self.nZ >= 1: items.append((-1, 'Z', self.nZ - 1))
        if self.nZ < kz: items.append((+1, 'Z', self.nZ))
        c = np.array([s * (eK[i] if w == 'K' else eZ[i]) for s, w, i in items])
        if not grad: return c, None, items
        dT, dk = F.dK(self.nm, r); d = F.B[self.nm]
        Jc = np.zeros((len(items), len(x)))
        for q, (s, w, i) in enumerate(items):
            v = vK[:, i] if w == 'K' else vZ[:, i]
            Jc[q, :self.m] = s * np.einsum('i,aij,j->a', v, dT, v); Jc[q, self.m] = s * (v @ dk @ v)
        if self.vary_r:
            h = 1e-6; xp = x.copy(); xp[self.m + 1] += h; xm = x.copy(); xm[self.m + 1] -= h
            cp = self.cons(xp, grad=False)[0]; cm = self.cons(xm, grad=False)[0]; Jc[:, self.m + 1] = (cp - cm) / (2 * h)
        return c, Jc, items
    def Gx(self, x):
        T, kap, r = self.unpack(x); return self.F.G(T, kap, r)
    def Jx(self, x):
        F = self.F; T, kap, r = self.unpack(x); J = np.zeros((self.m, len(x))); J[:, :self.m] = F.J(T, kap, r); J[:, self.m] = T
        if self.vary_r: J[:, self.m + 1] = F.Gr(T)
        return J
    def f(self, x):
        g = self.F.gs * self.Gx(x); return 0.5 * g @ g
    def df(self, x):
        return self.Jx(x).T @ (self.F.gs ** 2 * self.Gx(x))
    def in_chamber(self, x):
        c = self.cons(x, grad=False)[0]; return bool((c > 0).all()), c

def kkt(ch, x, delta, act_tol=10.0):
    """NNLS multipliers: grad f = sum lam_i grad c_i over constraints with c_i <= act_tol * delta. returns (relative residual, lam, active list)"""
    c, Jc, items = ch.cons(x); g = ch.df(x); act = [i for i in range(len(c)) if c[i] <= act_tol * delta]
    if not act: return 1.0 if np.linalg.norm(g) > 0 else 0.0, [], []
    lam, rn = so.nnls(Jc[act].T, g)
    return rn / max(np.linalg.norm(g), 1e-300), lam, [items[i] for i in act]

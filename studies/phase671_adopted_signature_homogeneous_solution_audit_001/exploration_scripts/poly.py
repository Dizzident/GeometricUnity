"""x672: load tables -> exact / float polynomial map  Upsilon(T) = c + M T + Q(T,T) + kappa T on R^216 (T coordinates)."""
import pickle, numpy as np
from fractions import Fraction as Fr

class Sys:
    def __init__(self, tag='1_2', op='E3A'):
        d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/tab_%s_%s.pkl' % (tag, op), 'rb'))
        self.meta = d['meta']; self.n = n = len(self.meta); self.g = d['g']
        q = d['q']; den = d['den']
        self.b0 = d['b0']; self.ch = d['ch']; self.L1 = d['L1']
        # exact sparse quadratic: Qx[k] = dict (i,l) i<=l -> Fraction (symmetrised: coefficient of x_i x_l)
        self.Qx = []
        for k in range(n):
            ii, ll = np.nonzero(q[k]); dd = {}
            for i, l in zip(ii.tolist(), ll.tolist()):
                key = (i, l) if i <= l else (l, i)
                dd[key] = dd.get(key, Fr(0)) + Fr(int(q[k, i, l]), int(den[k]))
            self.Qx.append({kk: v for kk, v in dd.items() if v != 0})
        nz0 = [i for i in range(n) if self.b0[i] != 0]
        # constant and linear part in T
        self.c = []; self.M = [[Fr(0)] * n for _ in range(n)]
        for k in range(n):
            v = self.ch[k] + sum(self.L1[k][i] * self.b0[i] for i in nz0)
            for (i, l), co in self.Qx[k].items():
                if self.b0[i] != 0 and self.b0[l] != 0: v += co * self.b0[i] * self.b0[l]
                if self.b0[l] != 0: self.M[k][i] += co * self.b0[l]
                if self.b0[i] != 0: self.M[k][l] += co * self.b0[i]
            self.c.append(v)
            for i in range(n): self.M[k][i] += self.L1[k][i]
        # float versions
        self.cf = np.array([float(x) for x in self.c])
        self.Mf = np.array([[float(x) for x in r] for r in self.M])
        self.Qf = np.zeros((n, n, n))
        for k in range(n):
            for (i, l), co in self.Qx[k].items():
                self.Qf[k, i, l] += float(co) / 2; self.Qf[k, l, i] += float(co) / 2
        self.deg = np.array([m['deg'] for m in self.meta]); self.leg = np.array([m['leg'] for m in self.meta]); self.Ppar = np.array([m['P'] for m in self.meta])
        self.kpart = np.array([1 if dd % 4 in (1, 2) else 0 for dd in self.deg])

    def F(self, T, kappa):
        return self.cf + self.Mf @ T + np.einsum('kil,i,l->k', self.Qf, T, T, optimize=True) + kappa * T

    def J(self, T, kappa):
        return self.Mf + 2 * np.einsum('kil,l->ki', self.Qf, T) + kappa * np.eye(self.n)

    def Fx(self, T, kappa):
        """exact (Fractions)"""
        out = []
        nz = [i for i in range(self.n) if T[i] != 0]
        for k in range(self.n):
            v = self.c[k] + kappa * T[k] + sum(self.M[k][i] * T[i] for i in nz)
            for (i, l), co in self.Qx[k].items():
                if T[i] != 0 and T[l] != 0: v += co * T[i] * T[l]
            out.append(v)
        return out

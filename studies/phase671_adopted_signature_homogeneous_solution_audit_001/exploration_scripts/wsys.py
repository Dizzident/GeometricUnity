import pickle, numpy as np
from fractions import Fraction as Fr
class WS:
    def __init__(self, tag='1_2', suffix=''):
        d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/Wsys_%s%s.pkl' % (tag, suffix), 'rb'))
        self.piv = d['piv']; self.c = d['cW']; self.M = d['MW']; self.Q = d['QW']; self.m = m = len(self.piv)
        self.cf = np.array([float(x) for x in self.c]); self.Mf = np.array([[float(x) for x in r] for r in self.M])
        self.Qf = np.zeros((m, m, m))
        for k in range(m):
            for (a, b), v in self.Q[k].items():
                self.Qf[k, a, b] += float(v) / 2; self.Qf[k, b, a] += float(v) / 2
    def F(self, T, kap): return self.cf + self.Mf @ T + np.einsum('kil,i,l->k', self.Qf, T, T, optimize=True) + kap * T
    def J(self, T, kap): return self.Mf + 2 * np.einsum('kil,l->ki', self.Qf, T) + kap * np.eye(self.m)
    def Fx(self, T, kap):
        out = []
        for k in range(self.m):
            v = self.c[k] + kap * T[k] + sum(self.M[k][i] * T[i] for i in range(self.m) if self.M[k][i] != 0)
            for (a, b), co in self.Q[k].items(): v += co * T[a] * T[b]
            out.append(v)
        return out
    def Jx(self, T, kap):
        J = [[self.M[k][i] for i in range(self.m)] for k in range(self.m)]
        for k in range(self.m):
            J[k][k] += kap
            for (a, b), co in self.Q[k].items():
                J[k][a] += co * T[b]; J[k][b] += co * T[a]
        return J

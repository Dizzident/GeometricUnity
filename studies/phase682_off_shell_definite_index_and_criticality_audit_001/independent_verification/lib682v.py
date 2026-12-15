"""VERIFIER 682 library. TABLE-FREE: everything from lin.npz + h3_*.npz (t1_tensor.py: matrix-representation route, float64),
rationalised by rounding to a common small denominator. No member tables of any study are read here.
P H(T) = PD + sum_m T_m Theta_m + kappa P ; Theta_m = (H0[m] + r HO[m]) / 3 ; K0 = sym(P H) ; antisymmetric part An = antisym(PD)
P G(T) = Pc + PD T + (1/2) sum_m T_m Theta_m T + kappa P T."""
import sys, json, pickle, math
from fractions import Fraction as Fr
import numpy as np
HERE = '/tmp/claude-1000/s/072839315055/scratchpad/chk/682/'
INP = '/home/josh/Documents/GitHub/GeometricUnity/studies/phase682_off_shell_definite_index_and_criticality_audit_001/input_points_from_exploration.json'
NAME = {45: 'p,P-', 49: 'p,P+', 59: 'k,P+', 63: 'k,P-'}

def _load():
    L = np.load(HERE + 'lin.npz')
    H0 = np.concatenate([np.load(HERE + 'h3_%d_%d.npz' % (a, a + 54))['H0'] for a in (0, 54, 108, 162)])
    HO = np.concatenate([np.load(HERE + 'h3_%d_%d.npz' % (a, a + 54))['HO'] for a in (0, 54, 108, 162)])
    return L, H0, HO

def rationalise(X, name, cands=(1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 384)):
    """returns (integer array N, denominator L) with X ~ N / L ; smallest candidate L for which L X is integral to 1e-4 absolute"""
    for Lc in cands:
        Y = X * Lc; N = np.rint(Y); dev = np.abs(Y - N).max()
        if dev < max(1e-9, 2e-15 * np.abs(X).max()):
            return N.astype(np.int64), Lc, dev
    raise RuntimeError('no small denominator for ' + name)

class Sys:
    def __init__(self, verbose=True):
        L, H0, HO = _load(); n = self.n = 216
        self.rep = {}
        def rat(X, nm):
            N, Lc, dev = rationalise(X, nm); self.rep[nm] = (Lc, float(dev), float(np.abs(X).max()))
            return N, Lc
        self.Pn, self.Pl = rat((L['Pg'] + L['Pg'].T) / 2, 'P'); self.rep['P asym'] = float(np.abs(L['Pg'] - L['Pg'].T).max())
        self.PD0n, self.PD0l = rat(L['PD0'], 'PD0'); self.PDOn, self.PDOl = rat(L['PDO'], 'PDO')
        self.Pc0n, self.Pc0l = rat(L['Pc0'], 'Pc0'); self.PcOn, self.PcOl = rat(L['PcO'], 'PcO')
        # total symmetry of the trilinear tensors
        self.rep['H0 sym(ij)'] = float(np.abs(H0 - H0.transpose(0, 2, 1)).max()); self.rep['H0 sym(mi)'] = float(np.abs(H0 - H0.transpose(1, 0, 2)).max())
        self.rep['HO sym(ij)'] = float(np.abs(HO - HO.transpose(0, 2, 1)).max()); self.rep['HO sym(mi)'] = float(np.abs(HO - HO.transpose(1, 0, 2)).max())
        self.H0n, self.H0l = rat(H0, 'H0'); self.HOn, self.HOl = rat(HO, 'HO')
        self.W = json.load(open(INP))['stableCoordinates']
        cd = pickle.load(open(HERE + 'cdeg.pkl', 'rb')); self.cdeg = cd['cdeg']; self.meta = cd['meta']
        # float copies
        self.P = self.Pn / self.Pl; self.PD0 = self.PD0n / self.PD0l; self.PDO = self.PDOn / self.PDOl
        self.Pc0 = self.Pc0n / self.Pc0l; self.PcO = self.PcOn / self.PcOl
        self.Th0 = self.H0n / (3.0 * self.H0l); self.ThO = self.HOn / (3.0 * self.HOl)
        if verbose:
            for k, v in self.rep.items(): print('   rationalisation / symmetry:', k, v)
    # ---------- blocks from the pattern of all matrices that can occur for T in W ----------
    def blocks(self):
        n = self.n; W = self.W
        adj = (self.Pn != 0) | (self.PD0n != 0) | (self.PDOn != 0) | (self.PD0n.T != 0) | (self.PDOn.T != 0)
        adj |= (np.abs(self.H0n[W]).sum(axis=0) != 0) | (np.abs(self.HOn[W]).sum(axis=0) != 0)
        lab = -np.ones(n, int); nc = 0
        for s in range(n):
            if lab[s] >= 0: continue
            st = [s]; lab[s] = nc
            while st:
                u = st.pop()
                for v in np.nonzero(adj[u])[0]:
                    if lab[v] < 0: lab[v] = nc; st.append(v)
            nc += 1
        comps = [np.nonzero(lab == q)[0].tolist() for q in range(nc)]
        return comps
    def named_blocks(self):
        comps = self.blocks(); assert sorted(len(c) for c in comps) == [45, 49, 59, 63], [len(c) for c in comps]
        return {NAME[len(c)]: c for c in comps}
    # ---------- float ----------
    def PDf(self, r): return self.PD0 + r * self.PDO
    def Thf(self, r): return self.Th0 + r * self.ThO
    def PHf(self, T216, kap, r):
        return self.PDf(r) + np.tensordot(T216, self.Thf(r), axes=(0, 0)) + kap * self.P
    def K0f(self, T216, kap, r):
        PH = self.PHf(T216, kap, r); return (PH + PH.T) / 2
    def Anf(self, r):
        PD = self.PDf(r); return (PD - PD.T) / 2
    def PGf(self, T216, kap, r):
        return self.Pc0 + r * self.PcO + self.PDf(r) @ T216 + 0.5 * np.tensordot(T216, self.Thf(r), axes=(0, 0)) @ T216 + kap * (self.P @ T216)
    # ---------- exact ----------
    def x_lin(self, r):
        """exact P, PD, Pc as lists of Fractions for member r (Fraction)"""
        n = self.n
        P = [[Fr(int(self.Pn[i, j]), self.Pl) for j in range(n)] for i in range(n)]
        PD = [[Fr(int(self.PD0n[i, j]), self.PD0l) + r * Fr(int(self.PDOn[i, j]), self.PDOl) for j in range(n)] for i in range(n)]
        Pc = [Fr(int(self.Pc0n[i]), self.Pc0l) + r * Fr(int(self.PcOn[i]), self.PcOl) for i in range(n)]
        return P, PD, Pc
    def x_PH(self, Tw, kap, r):
        """exact P H(T) for T given on the stable coordinates W (list of Fractions), all 216 x 216"""
        n = self.n; P, PD, Pc = self.x_lin(r)
        # integer-combination with a common denominator for T
        num0 = np.zeros((n, n), dtype=object); numO = np.zeros((n, n), dtype=object)
        for a, m in enumerate(self.W):
            if Tw[a] == 0: continue
            num0 += self.H0n[m].astype(object) * Tw[a]; numO += self.HOn[m].astype(object) * Tw[a]
        PH = [[PD[i][j] + kap * P[i][j] + (Fr(num0[i, j]) / (3 * self.H0l) if num0[i, j] != 0 else 0) + (r * Fr(numO[i, j]) / (3 * self.HOl) if (r != 0 and numO[i, j] != 0) else 0)
               for j in range(n)] for i in range(n)]
        return PH, PD, P, Pc
    def x_PG(self, Tw, kap, r, PH, PD, P, Pc):
        """exact P G = Pc + (1/2)(PD + kappa P + PH) T  on all 216 rows (since PH - PD - kappa P = sum T Theta)"""
        n = self.n; W = self.W
        return [Pc[i] + sum((PD[i][m] + kap * P[i][m] + PH[i][m]) * Tw[a] for a, m in enumerate(W)) / 2 for i in range(n)]

def load_points():
    d = json.load(open(INP))
    return d
def fr_list(v): return [Fr(x) for x in v]

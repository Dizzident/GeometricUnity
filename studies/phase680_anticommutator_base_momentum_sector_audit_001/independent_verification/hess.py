"""VERIFIER hess: second variation of the cubic c3(T) = <T, O_r(T^T)> on V^stab, from the definition (three placements),
in the 128-dim matrix representation (float64).   D^2 c3(T)[s,t] = At(s;T,t) + At(t;T,s) + At(T;s,t),
At(x;y,z) = <x, O(y^z + z^y)>.  Returned per part (E3A, Top^):  FX[s,t] = At(s;T,t),  FY[s,t] = At(T;s,t)."""
import pickle, numpy as np, time, sys
import geo, mrep
W = '/tmp/claude-1000/s/072839315055/scratchpad/chk/680/'

class Ctx:
    def __init__(self, side):
        self.side = side
        dat = pickle.load(open(W + 'inv_%s.pkl' % side, 'rb'))
        self.Tb = dat['T'].tocsc(); self.g = dat['g']; self.C13 = dat['C13']; self.deg = dat['deg']; self.w = dat['w']
        self.n = self.Tb.shape[1]
        self.R = mrep.Rep(self.g); R = self.R
        Tr = self.Tb.tocsr()
        self.urows = np.unique(self.Tb.indices)
        self.Tsub = Tr[self.urows].tocsc()                      # (U, n)
        j = self.urows >> 14; J = self.urows & 16383
        self.uj = j[:, None] * np.ones((1, 128), dtype=np.int64)
        self.urow = R.perm[J].astype(np.int64); self.ucol = np.arange(128)[None, :] * np.ones((len(J), 1), dtype=np.int64)
        self.uval = R.val[J] / 128.0
        # permutation data for left/right multiplication by G^b and G_j
        G = R.G; Gu = R.Gup
        self.pL = np.array([np.argmax(np.abs(G[a]), axis=1) for a in range(14)])               # row i -> column
        self.cLu = np.array([Gu[a][np.arange(128), self.pL[a]] for a in range(14)])            # G^a[i, pL]
        self.cL = np.array([G[a][np.arange(128), self.pL[a]] for a in range(14)])
        self.qR = np.array([np.argmax(np.abs(G[a]), axis=0) for a in range(14)])               # column l -> row
        self.cRu = np.array([Gu[a][self.qR[a], np.arange(128)] for a in range(14)])
        self.cR = np.array([G[a][self.qR[a], np.arange(128)] for a in range(14)])
        self.B = np.arange(14)

    def basis_dense(self, col):
        c = self.Tb[:, col]
        return self.R.dense(c.indices, c.data)

    def combo_dense(self, coefs):
        """dense field of sum_i coefs[i] * basis_i  (coefs: length n float/int array)"""
        v = self.Tb @ np.asarray(coefs, dtype=np.float64)
        nz = np.nonzero(v)[0]
        return self.R.dense(nz, v[nz])

    def pair_all(self, X):
        """vector of <b_i, X> for all basis vectors b_i."""
        c = (self.uval * X[self.uj, self.urow, self.ucol]).sum(axis=1)
        return -(self.Tsub.T @ c)

    # fast O_of_W using the signed-permutation structure of the generators
    def O_of_W(self, Wz):
        B = self.B
        for a in range(14): Wz[a, a] = 0.0
        # left: (G^b M)[i,:] = cLu[b,i] M[pL[b,i],:]
        Rl = (Wz[:, B[:, None], self.pL, :] * self.cLu[None, :, :, None]).sum(axis=1)                 # sum_b G^b W_jb
        Cl_ = (Wz[B[:, None], :, self.pL, :].transpose(2, 0, 1, 3) * self.cLu[None, :, :, None]).sum(axis=1)   # sum_a G^a W_aj
        Q = (Rl[B[:, None], self.pL, :] * self.cLu[:, :, None]).sum(axis=0)
        L = Q[self.pL, :] * self.cL[:, :, None] - Rl + Cl_
        # right: (M G^b)[:,l] = M[:,qR[b,l]] cRu[b,l]
        Rr = (Wz[:, B[:, None], :, self.qR].transpose(2, 0, 3, 1) * self.cRu[None, :, None, :]).sum(axis=1)   # sum_b W_jb G^b
        Cr = (Wz[B[:, None], :, :, self.qR].transpose(2, 0, 3, 1) * self.cRu[None, :, None, :]).sum(axis=1)   # sum_a W_aj G^a  -> [j]
        Qp = (Cr[B[:, None], :, self.qR].transpose(0, 2, 1) * self.cRu[:, None, :]).sum(axis=0)
        Rt = Qp[:, self.qR].transpose(1, 0, 2) * self.cR[:, None, :] + Rr - Cr
        X0 = -(L + Rt)
        Om = self.R.Omh
        XO = -(np.matmul(Om, L) - np.matmul(Rt, Om))
        return X0, XO

    def prep_T(self, T):
        return dict(T=T, P=self.R.P_of_T(T))

    def col(self, pT, t):
        """returns 4 vectors (over all basis s): FX0, FXO, FY0, FYO for the given dense t."""
        Wm = self.R.wedge_sym(pT['T'], t)
        X0, XO = self.O_of_W(Wm)
        P0, PO = pT['P']
        Y0 = self.R.Y_of(P0, t); YO = self.R.Y_of(PO, t)
        return self.pair_all(X0), self.pair_all(XO), self.pair_all(Y0), self.pair_all(YO)

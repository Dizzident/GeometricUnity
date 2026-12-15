"""VERIFIER mrep: real 128-dim matrix representation of Cl(m, g) ({G_a,G_b} = 2 g_ab) and the cubic term of the action.
All floating point (float64); quantities with known denominators are rounded to exact rationals by the callers.
Fields: arrays t[j] (14,128,128) = LOWER components t_j as matrices.
   O_r(w)_j = - sum_{a<b} g^a g^b {(1 + rT Top^) G_j G_a G_b, w_ab}    (j,a,b distinct),  (T^T)_ab = [T_a,T_b]
   <s,t> = sum_j g^j (-scal(s_j t_j)),  scal = trace/128.
"""
import numpy as np, math

class Rep:
    def __init__(self, g):
        self.g = [int(x) for x in g]; g = self.g
        X = np.array([[0., 1.], [1., 0.]]); Y = np.array([[0., 1.], [-1., 0.]]); Z = np.array([[1., 0.], [0., -1.]]); I2 = np.eye(2)
        pos = [a for a in range(14) if g[a] > 0]; neg = [a for a in range(14) if g[a] < 0]
        assert len(pos) == 7 and len(neg) == 7
        def chain(k, M):
            out = np.array([[1.0]])
            for q in range(7):
                out = np.kron(out, Z if q < k else (M if q == k else I2))
            return out
        U = [None] * 14
        for k in range(7):
            U[pos[k]] = chain(k, X); U[neg[k]] = chain(k, Y)
        self.G = np.array([math.sqrt(abs(g[a])) * U[a] for a in range(14)])          # G_a
        self.Gup = np.array([self.G[a] / g[a] for a in range(14)])                    # G^a = g^a G_a
        for a in range(14):
            for b in range(14):
                ac = self.G[a] @ self.G[b] + self.G[b] @ self.G[a]
                assert np.abs(ac - (2 * g[a] if a == b else 0) * np.eye(128)).max() < 1e-12
        Top = np.eye(128)
        for a in range(14): Top = Top @ self.G[a]
        t2 = (Top @ Top)[0, 0]; self.rt = math.sqrt(t2); assert abs(t2 - 2304) < 1e-8
        self.Omh = Top / self.rt
        # monomial tables: e_J = prod_{a in J increasing} G_a  as (perm, val): E_J[i, perm[J,i]] = val[J,i]
        NM = 1 << 14
        perm = np.zeros((NM, 128), dtype=np.int32); val = np.zeros((NM, 128))
        perm[0] = np.arange(128); val[0] = 1.0
        gp = []; gv = []
        for a in range(14):
            p = np.argmax(np.abs(self.G[a]), axis=1); gp.append(p); gv.append(self.G[a][np.arange(128), p])
        for J in range(1, NM):
            a = J.bit_length() - 1; J0 = J ^ (1 << a)          # e_J = e_J0 G_a (a largest)
            # (E_J0 G_a)[i, k]: E_J0[i, p0[i]] * G_a[p0[i], gp[p0[i]]]
            p0 = perm[J0]; perm[J] = gp[a][p0]; val[J] = val[J0] * gv[a][p0]
        self.perm = perm; self.val = val

    def dense(self, rows, vals):
        """field from sparse 'upper-basis' data: rows = b*16384 + J, vals coefficients t^b_J.  returns LOWER components t_b = g_b t^b."""
        t = np.zeros((14, 128, 128)); ar = np.arange(128)
        for rw, v in zip(rows, vals):
            b = int(rw) >> 14; J = int(rw) & 16383
            t[b, ar, self.perm[J]] += (v * self.g[b]) * self.val[J]
        return t

    def pair(self, s, t):
        return -sum(np.einsum('ik,ki->', s[j], t[j]) / self.g[j] for j in range(14)) / 128.0

    # ---- O_r applied to the Clifford-valued "two-form" given by W[a,b] (only a != b used; W_ab need not be antisymmetric:
    #      returns  - sum_{a != b, a,b != j} g^a g^b {Gam_jab, W_ab}   split into the E3A part and the Top^ part)
    def O_of_W(self, W):
        G, Gu = self.G, self.Gup
        Wz = W.copy()
        for a in range(14): Wz[a, a] = 0.0
        # left sums
        Rl = np.einsum('bik,jbkl->jil', Gu, Wz)          # R_j  = sum_b G^b W_jb
        Cl_ = np.einsum('aik,ajkl->jil', Gu, Wz)         # C_j  = sum_a G^a W_aj
        Q = np.einsum('aik,akl->il', Gu, Rl)             # Q    = sum_a G^a sum_b G^b W_ab
        L = np.einsum('jik,kl->jil', G, Q) - Rl + Cl_
        # right sums
        Rr = np.einsum('jbik,bkl->jil', Wz, Gu)          # R'_j = sum_b W_jb G^b
        Cr = np.einsum('ajik,akl->jil', Wz, Gu)          # C'_j = sum_a W_aj G^a
        # Q' = sum_{a != b} W_ab G^a G^b = sum_b (sum_a W_ab G^a) G^b
        Qp = np.einsum('bik,bkl->il', Cr, Gu)
        Rt = np.einsum('ik,jkl->jil', Qp, G) + Rr - Cr
        X0 = -(L + Rt)
        XO = -(np.einsum('ik,jkl->jil', self.Omh, L) - np.einsum('jik,kl->jil', Rt, self.Omh))
        return X0, XO

    def wedge_sym(self, T, t):
        """W_ab = [T_a, t_b]  (so that sum_{a != b} over W reproduces the symmetrised (T^t + t^T) two-form)."""
        Ts = T.reshape(14 * 128, 128); th = t.transpose(1, 0, 2).reshape(128, 14 * 128)
        M1 = (Ts @ th).reshape(14, 128, 14, 128).transpose(0, 2, 1, 3)           # T_a t_b
        ts = t.reshape(14 * 128, 128); Th = T.transpose(1, 0, 2).reshape(128, 14 * 128)
        M2 = (ts @ Th).reshape(14, 128, 14, 128).transpose(2, 0, 1, 3)           # t_b T_a  -> index [a,b]
        return M1 - M2

    def O_TT(self, T):
        """O(T^T)_j parts: (T^T)_ab = [T_a,T_b]; O = - sum_{a<b} = -(1/2) sum_{a != b}."""
        W = self.wedge_sym(T, T)
        X0, XO = self.O_of_W(W)
        return 0.5 * X0, 0.5 * XO

    def P_of_T(self, T):
        """P_ab = sum_{j != a,b} g^j (T_j Gam_jab + Gam_jab T_j), a != b; parts (E3A, Top^).
        Then <T, O(s^t + t^s)> = sum_{a != b} g^a g^b scal(P_ab [s_a, t_b]).
        Gam_jab = G_j G_a G_b (distinct).  sum_j g^j T_j G_j = TG, sum_j g^j G_j T_j = GT."""
        G, Gu = self.G, self.Gup
        P0 = np.zeros((14, 14, 128, 128)); PO = np.zeros((14, 14, 128, 128))
        TG = np.einsum('jik,jkl->il', T, Gu); GT = np.einsum('jik,jkl->il', Gu, T)
        for a in range(14):
            for b in range(14):
                if a == b: continue
                Gab = G[a] @ G[b]
                # sum over j != a,b: T_j G^j G_a G_b  and  G^j G_a G_b T_j = G_a G_b G^j T_j
                TGx = TG - T[a] @ Gu[a] - T[b] @ Gu[b]
                GTx = GT - Gu[a] @ T[a] - Gu[b] @ T[b]
                A1 = TGx @ Gab; A2 = Gab @ GTx
                P0[a, b] = A1 + A2
                # Top^ part: T_j Om^ G_j G_a G_b + Om^ G_j G_a G_b T_j ;  Om^ G_j = -G_j Om^ ; Om^ commutes with G_a G_b
                # T_j Om^ G^j Gab = -T_j G^j Om^ Gab = -(TGx) Om^ Gab ;  Om^ G^j Gab T_j = Om^ Gab G^j T_j = Om^ A2
                PO[a, b] = -(TGx @ self.Omh @ Gab) + self.Omh @ A2
        return P0, PO

    def Y_of(self, P, t):
        """Y(t)_a with <s, Y(t)> = sum_{a != b} g^a g^b scal(P_ab [s_a, t_b]) = sum_a g^a (-scal(s_a Y_a)):
        Y_a = - sum_{b != a} g^b (t_b P_ab - P_ab t_b)."""
        g = self.g
        Y = np.zeros((14, 128, 128))
        tg = np.array([t[b] / g[b] for b in range(14)])
        th = tg.transpose(1, 0, 2).reshape(128, 14 * 128); tv = tg.reshape(14 * 128, 128)
        for a in range(14):
            Pa = P[a].copy(); Pa[a] = 0.0
            Y[a] = -(th @ Pa.reshape(14 * 128, 128) - Pa.transpose(1, 0, 2).reshape(128, 14 * 128) @ tv)
        return Y

    def c3(self, T, rT):
        X0, XO = self.O_TT(T)
        return self.pair(T, X0 + rT * XO)

"""x672 core.  Y = Aff(4)/O(1,3), tautological metric g(dx,dx) + L G_lambda, L = 1, exact rational arithmetic.
Frame: basis of m = e0..e3, S01,S02,S03,S12,S13,S23, D0,D1,D2, I (hom.py of x666), rescaled so the Gram is integral and small:
   g = [1,-1,-1,-1, -2,-2,-2, 2,2,2, 2,6,3, gI],  gI = 16(1-4 lam) sI^2.
Abstract Clifford algebra  G_a G_b + G_b G_a = 2 g_ab, monomials e_J (bitmask, increasing order).
One-forms: lists of 14 multivectors T_a = T(e_a) (LOWER index).  Multivector = dict {J: Fraction}.
Wang:  invariant connection  A: m -> Cl,  F(A)_ab = [A_a,A_b] - C_ab^c A_c - C_ab^k sigma(ad k),   B = sigma o Lambda.
"""
import sys, math, itertools
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x666')
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import hom

NAX = 14; NM = 1 << NAX; DIM = NAX * NM
JJ = np.arange(NM, dtype=np.int64)
POP = np.array([bin(x).count('1') for x in range(NM)], dtype=np.int64)
# sign table for 7-bit halves: inv(I,J) = #{(i in I, j in J): i > j}
_h = np.arange(128)
_inv7 = np.zeros((128, 128), dtype=np.int64)
for a in range(7):
    _inv7 += (((_h[None, :] >> a) & 1) * POP[(_h[:, None] >> (a + 1))])
_pop7 = POP[:128]


def sgn(I, J):
    """sign s(I,J) with e_I e_J = s(I,J) G(I&J) e_{I^J}; numpy arrays or ints"""
    I = np.asarray(I, dtype=np.int64); J = np.asarray(J, dtype=np.int64)
    Il = I & 127; Ih = I >> 7; Jl = J & 127; Jh = J >> 7
    par = (_inv7[Il, Jl] + _inv7[Ih, Jh] + _pop7[Ih] * _pop7[Jl]) & 1
    return 1 - 2 * par


class Geom:
    def __init__(self, lam=Fr(1, 2)):
        lam = Fr(lam); self.lam = lam
        eta, B, names, Nm, diags, C = hom.structure(4)
        self.names = names
        one = Fr(1)
        g0 = hom.gram(4, names, diags, lam, Fr(1), Fr(1), one)
        gI0 = Fr(g0[13])
        sI = Fr(gI0.denominator)
        while (gI0 * (sI / 2) ** 2).denominator == 1: sI = sI / 2
        sc = [Fr(1)] * 4 + [Fr(1, 2)] * 6 + [Fr(1, 2), Fr(1, 2), Fr(1, 4), sI] + [Fr(1)] * 6
        self.sc = sc
        g = [Fr(g0[a]) * sc[a] ** 2 for a in range(14)]
        assert all(x.denominator == 1 for x in g)
        self.g = [int(x) for x in g]
        Ng = 20
        Cs = np.empty((Ng, Ng, Ng), dtype=object)
        for a in range(Ng):
            for b in range(Ng):
                for c in range(Ng): Cs[a, b, c] = Fr(C[a, b, c]) * sc[a] * sc[b] / sc[c]
        self.C = Cs
        gg = self.g
        Lam = [[[Fr(1, 2) * Cs[a, b, c] + Fr(1, 2) * (Cs[c, a, b] * gg[b] + Cs[c, b, a] * gg[a]) / gg[c] for b in range(14)] for c in range(14)] for a in range(14)]
        self.Lam = Lam        # Lam[a][c][b] = (Lambda(e_a) e_b)^c
        self.K = [[[Cs[k, b, c] for b in range(14)] for c in range(14)] for k in range(14, 20)]   # ad(k)|_m : K[k][c][b]
        for A in self.K + self.Lam:
            for c in range(14):
                for b in range(14): assert gg[c] * A[c][b] + gg[b] * A[b][c] == 0
        # [m,m] subset m + h; [h,m] subset m
        for k in range(14, 20):
            for b in range(14):
                for c in range(14, 20): assert Cs[k, b, c] == 0
        # torsion-free
        for a in range(14):
            for b in range(14):
                for c in range(14): assert Lam[a][c][b] - Lam[b][c][a] == Cs[a, b, c]
        self.w = []; self.ftype = []
        for nm in names[:14]:
            if nm[0] == 'e': self.w.append(1 << nm[1]); self.ftype.append(0)
            elif nm[0] == 'S': self.w.append((1 << nm[1]) | (1 << nm[2])); self.ftype.append(1)
            else: self.w.append(0); self.ftype.append(1 if nm[0] == 'D' else 2)
        self.GP = np.ones(NM, dtype=np.int64)
        for a in range(14): self.GP = np.where((JJ >> a) & 1 == 1, self.GP * gg[a], self.GP)
        self.sig = [1 if x > 0 else -1 for x in gg]

    # ---------- Riemann / Ricci (exact) in this frame
    def riemann(self):
        C = self.C; Lam = self.Lam
        LamM = [np.array(Lam[a], dtype=object) for a in range(14)]
        KM = [np.array(self.K[k], dtype=object) for k in range(6)]
        R = {}
        for a in range(14):
            for b in range(14):
                M = LamM[a].dot(LamM[b]) - LamM[b].dot(LamM[a])
                for c in range(14):
                    if C[a, b, c] != 0: M = M - LamM[c] * C[a, b, c]
                for k in range(6):
                    if C[a, b, 14 + k] != 0: M = M - KM[k] * C[a, b, 14 + k]
                R[(a, b)] = M
        return R


# ---------------- dict multivectors
class Cl:
    def __init__(self, G):
        self.g = G.g; self.G = G
        self.GP = [int(x) for x in G.GP]

    def mul(self, X, Y):
        out = {}
        GP = self.GP
        for I, u in X.items():
            for J, v in Y.items():
                c = u * v * int(sgn(I, J)) * GP[I & J]
                K = I ^ J
                out[K] = out.get(K, 0) + c
        return {k: v for k, v in out.items() if v != 0}

    @staticmethod
    def add(X, Y, cy=1):
        out = dict(X)
        for k, v in Y.items():
            out[k] = out.get(k, 0) + cy * v
        return {k: v for k, v in out.items() if v != 0}

    @staticmethod
    def scale(X, c):
        return {k: v * c for k, v in X.items()} if c != 0 else {}

    def comm(self, X, Y): return self.add(self.mul(X, Y), self.mul(Y, X), -1)
    def acomm(self, X, Y): return self.add(self.mul(X, Y), self.mul(Y, X), 1)

    def sigma(self, A):
        """A[c][d] = A^c_d (g-antisymmetric).  sigma(A) = (1/2) sum_{c<d} (A^c_d/g_d) e_cd ; [sigma(A),G_f] = G_d A^d_f"""
        out = {}
        for c in range(14):
            for d in range(c + 1, 14):
                if A[c][d] != 0: out[(1 << c) | (1 << d)] = Fr(A[c][d]) / (2 * self.g[d])
        return out

    def gam(self, *idx):
        X = {0: Fr(1)}
        for a in idx: X = self.mul(X, {1 << a: Fr(1)})
        return X

    def volume(self):
        return {NM - 1: Fr(1)}

    # operators on 2-forms w: dict (a,b) a<b -> multivector (lower indices)
    def E3(self, w, cL=-1, cR=-1, pre=None):
        """O(w)_j = sum_{a<b} g^a g^b ( cL * M G_jab w_ab + cR * w_ab M G_jab ),  M = pre (multivector) or 1.
        E3A: cL = cR = -1.  E3C (real form of i(L-R)): cL = 1, cR = -1."""
        res = []
        for j in range(14):
            acc = {}
            for (a, b), W in w.items():
                if a == j or b == j or not W: continue
                G3 = self.gam(j, a, b)
                if pre is not None: G3 = self.mul(pre, G3)
                f = Fr(1, self.g[a] * self.g[b])
                if cL: acc = self.add(acc, self.mul(G3, W), cL * f)
                if cR: acc = self.add(acc, self.mul(W, G3), cR * f)
            res.append(acc)
        return res

    def wedge(self, T, S=None):
        S = T if S is None else S
        return {(a, b): self.comm(T[a], S[b]) for a in range(14) for b in range(a + 1, 14) if T[a] and S[b]}

    def Bform(self):
        return [self.sigma(self.G.Lam[a]) for a in range(14)]

    def curv(self, A):
        """Wang curvature of the invariant connection A (list of 14 multivectors)"""
        C = self.G.C
        sK = [self.sigma(self.G.K[k]) for k in range(6)]
        F = {}
        for a in range(14):
            for b in range(a + 1, 14):
                X = self.comm(A[a], A[b]) if (A[a] and A[b]) else {}
                for c in range(14):
                    if C[a, b, c] != 0 and A[c]: X = self.add(X, A[c], -C[a, b, c])
                for k in range(6):
                    if C[a, b, 14 + k] != 0: X = self.add(X, sK[k], -C[a, b, 14 + k])
                if X: F[(a, b)] = X
        return F

    def dB(self, T, Bf=None):
        """(d_B T)_ab = [B_a,T_b] - [B_b,T_a] - C_ab^c T_c"""
        Bf = self.Bform() if Bf is None else Bf
        C = self.G.C; out = {}
        for a in range(14):
            for b in range(a + 1, 14):
                X = {}
                if Bf[a] and T[b]: X = self.add(X, self.comm(Bf[a], T[b]))
                if Bf[b] and T[a]: X = self.add(X, self.comm(Bf[b], T[a]), -1)
                for c in range(14):
                    if C[a, b, c] != 0 and T[c]: X = self.add(X, T[c], -C[a, b, c])
                if X: out[(a, b)] = X
        return out

    def pair(self, T, S):
        """<T,S> = sum_j g^j (-scal(T_j S_j))"""
        tot = Fr(0)
        for j in range(14):
            for J, u in T[j].items():
                v = S[j].get(J)
                if v is not None: tot -= Fr(u * v * int(sgn(J, J)) * self.GP[J], self.g[j])
        return tot

    def Hact(self, k, T):
        """(k.T)_c = [sigma(K_k), T_c] - sum_b K^b_c T_b   (zero iff T equivariant)"""
        s = self.sigma(self.G.K[k]); out = []
        for c in range(14):
            X = self.comm(s, T[c]) if T[c] else {}
            for b in range(14):
                if self.G.K[k][b][c] != 0 and T[b]: X = self.add(X, T[b], -self.G.K[k][b][c])
            out.append(X)
        return out


def of_add(T, S, c=1):
    return [Cl.add(T[a], S[a], c) for a in range(14)]


def of_scale(T, c):
    return [Cl.scale(T[a], c) for a in range(14)]


def tw_add(w1, w2, c=1):
    out = dict(w1)
    for k, v in w2.items():
        out[k] = Cl.add(out.get(k, {}), v, c)
    return {k: v for k, v in out.items() if v}


# ---------------- sparse H-action on V = m (x) Cl (upper components), from x667 geom.py
def lcd(M):
    d = 1
    for r in M:
        for x in r: d = d * Fr(x).denominator // math.gcd(d, Fr(x).denominator)
    return d


def int_scaled(A):
    D = lcd(A)
    return [[int(Fr(x) * D) for x in r] for r in A], D


def rho_sparse(Aint):
    rows = []; cols = []; data = []
    for b in range(NAX):
        for c in range(NAX):
            if Aint[c][b] != 0:
                rows.append(c * NM + JJ); cols.append(b * NM + JJ); data.append(np.full(NM, Aint[c][b], dtype=np.int64))
    for c in range(NAX):
        for d in range(NAX):
            if c == d or Aint[d][c] == 0: continue
            lo, hi = min(c, d), max(c, d)
            between = ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1)
            sel = np.nonzero(((JJ >> c) & 1 == 1) & ((JJ >> d) & 1 == 0))[0]
            sg = 1 - 2 * (POP[sel & between] & 1)
            tgt = sel ^ (1 << c) ^ (1 << d)
            val = (Aint[d][c] * sg).astype(np.int64)
            for b in range(NAX):
                rows.append(b * NM + tgt); cols.append(b * NM + sel); data.append(val)
    M = sp.coo_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, DIM), dtype=np.int64)
    return M.tocsr()


def basis_labels(G):
    wJ = np.zeros(NM, dtype=np.int64); dega = np.zeros(NM, dtype=np.int64); degb = np.zeros(NM, dtype=np.int64); degc = np.zeros(NM, dtype=np.int64)
    for a in range(NAX):
        bit = (JJ >> a) & 1
        wJ ^= bit * G.w[a]
        if a < 4: dega += bit
        elif a < 13: degb += bit
        else: degc += bit
    f = np.concatenate([np.full(NM, G.ftype[b] if b != 13 else 2, dtype=np.int64) for b in range(NAX)])
    w = np.concatenate([wJ ^ G.w[b] for b in range(NAX)])
    return f, np.tile(dega, NAX), np.tile(degb, NAX), np.tile(degc, NAX), w


PRIME = 2147483647


def rref_modp(A, p=PRIME):
    A = np.array(A, dtype=np.int64) % p; m, n = A.shape; r = 0; piv = []
    for c in range(n):
        if r == m: break
        nzr = np.nonzero(A[r:, c])[0]
        if len(nzr) == 0: continue
        pr = r + int(nzr[0])
        if pr != r: A[[r, pr]] = A[[pr, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        f = A[:, c].copy(); f[r] = 0
        nz = np.nonzero(f)[0]
        if len(nz):
            A[nz] = (A[nz] - (f[nz][:, None] * A[r][None, :]) % p) % p
        piv.append(c); r += 1
    return A[:r], piv


def nullspace_modp(A, p=PRIME):
    n = A.shape[1]
    Rm, piv = rref_modp(A, p)
    ps = set(piv)
    free = [c for c in range(n) if c not in ps]
    basis = np.zeros((len(free), n), dtype=np.int64)
    for i, f in enumerate(free):
        basis[i, f] = 1
        if piv: basis[i, piv] = (-Rm[:, f]) % p
    return basis, piv, free


def ratrec(a, p=PRIME):
    a %= p
    if a == 0: return Fr(0)
    Bd = math.isqrt(p // 2)
    r0, r1 = p, a; s0, s1 = 0, 1
    while r1 > Bd:
        q = r0 // r1
        r0, r1 = r1, r0 - q * r1
        s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > Bd: return None
    if s1 < 0: r1, s1 = -r1, -s1
    if math.gcd(r1, s1) != 1: return None
    return Fr(r1, s1)


def invariants(G, log=print):
    """exact integer basis of (m (x) Cl)^{so(1,3)} in upper components; returns dict"""
    Kint = [int_scaled(A) for A in G.K]
    rhoK = [rho_sparse(A) for A, D in Kint]
    f, da, db, dc, w = basis_labels(G)
    ws = (w >> 1) & 7; w0 = w & 1
    allowed = (ws == 0) | (ws == 7)
    key = (((f * 5 + da) * 10 + db) * 2 + dc) * 16 + w
    cand = np.nonzero(allowed)[0]
    order = cand[np.argsort(key[cand], kind='stable')]
    ks = key[order]; bounds = np.nonzero(np.diff(ks))[0] + 1
    blocks_ = np.split(order, bounds)
    # K order in hom: K01,K02,K03,K12,K13,K23
    gens = [rhoK[0].tocsc(), rhoK[3].tocsc(), rhoK[5].tocsc()]
    allg = [m.tocsr() for m in rhoK]
    vecs = []; ub = 0; fails = 0; meta = []
    for cols in blocks_:
        mats = []
        for Kc in gens:
            sub = Kc[:, cols].tocoo()
            if sub.nnz == 0: continue
            ur, inv = np.unique(sub.row, return_inverse=True)
            D = np.zeros((len(ur), len(cols)), dtype=np.int64)
            np.add.at(D, (inv, sub.col), sub.data)
            mats.append(D)
        if mats:
            basis, piv, free = nullspace_modp(np.vstack(mats))
        else:
            basis = np.eye(len(cols), dtype=np.int64); free = list(range(len(cols)))
        ub += basis.shape[0]
        for v, fc in zip(basis, free):
            fr = [ratrec(int(z)) for z in v]
            if any(z is None for z in fr): fails += 1; continue
            d = 1
            for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
            vi = np.array([int(z * d) for z in fr], dtype=np.int64)
            full = np.zeros(DIM, dtype=np.int64); full[cols] = vi
            if any((m @ full).any() for m in allg): fails += 1; continue
            c0 = cols[0]
            vecs.append(full)
            meta.append(dict(pivot=int(cols[fc]), pivval=int(d), deg=int(da[c0] + db[c0] + dc[c0]), tri=(int(da[c0]), int(db[c0]), int(dc[c0])),
                             leg=int(f[c0]), T=int(w0[c0]), P=int(ws[c0] & 1)))
    log('invariants: mod-p kernel dim (upper bound) %d ; exactly verified %d ; failures %d ; candidate dim %d ; blocks %d' % (ub, len(vecs), fails, len(cand), len(blocks_)))
    # the discarded classes (spatial parities not all equal) contain no invariant: not re-proved here (rotation invariance argument);
    # the count is cross-checked against the weight formula by the caller.
    return np.array(vecs, dtype=np.int64), meta


def weight_count():
    def lam_weights(wts):
        cur = {(0, (0, 0)): 1}
        for wv in wts:
            new = dict(cur)
            for (k, (a, b)), mlt in cur.items():
                kk = (k + 1, (a + wv[0], b + wv[1])); new[kk] = new.get(kk, 0) + mlt
            cur = new
        return cur
    w13 = [(1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (1, -1), (-1, 1), (-1, -1), (0, 0), (0, 0)]
    terms = [((0, 0), 1), ((1, 1), -1), ((1, -1), -1), ((2, 0), 1)]
    lam = lam_weights(w13)
    out = {}
    for leg, wl in (('tangent', w13[:4]), ('fibre', w13[4:])):
        res = {}
        for (k, (a, b)), mlt in lam.items():
            for wv in wl:
                wt = (a + wv[0], b + wv[1])
                for (tw, sg_) in terms:
                    if wt == tw: res[k] = res.get(k, 0) + sg_ * mlt
        out[leg] = [res.get(k, 0) for k in range(15)]
    return out


def to_oneform(G, vec):
    """integer upper-component vector -> list of 14 dict multivectors (lower components)"""
    T = [dict() for _ in range(14)]
    nz = np.nonzero(vec)[0]
    for r in nz:
        b = int(r) // NM; J = int(r) % NM
        T[b][J] = Fr(int(vec[r]) * G.g[b])
    return T

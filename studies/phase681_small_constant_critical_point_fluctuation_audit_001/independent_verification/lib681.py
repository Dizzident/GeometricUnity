"""VERIFIER 681 library (route B: exact tables of phase679's exploration, read-only from the scratch pickles member_*.pkl).
INHERITED: c, D, N, A_I, P (pairing Gram), degrees, P-parity labels on the 216 invariants (g680.build_member output).
OWN: Newton in mpmath, K0 assembly, block split, inertia (exact Bareiss minors + mp eigenvalues), kernel, Schur index, exponents."""
import sys, pickle, json, math, random
from fractions import Fraction as Fr
import numpy as np, mpmath as mp
X680 = '/tmp/claude-1000/s/072839315055/scratchpad/x680/'
REPO = '/home/josh/Documents/GitHub/GeometricUnity/studies/'
G679 = REPO + 'phase679_anticommutator_action_critical_point_audit_001/exploration_starting_guesses.json'
BLK = {0: '(p,P+)', 1: '(p,P-)', 2: '(k,P+)', 3: '(k,P-)'}

class Member:
    def __init__(self, r_tag='0_1', mb=None):
        mb = mb or pickle.load(open(X680 + 'member_%s.pkl' % r_tag, 'rb'))
        self.mb = mb; n = self.n = mb['n']
        self.c = mb['c']; self.D = mb['D']; self.P = mb['P']; self.AI = mb['AI']; self.deg = mb['deg']; self.Ppar = mb['Ppar']
        third = Fr(1, 3)
        self.Q = [{ab: v * third for ab, v in q.items()} for q in mb['N']]      # G = c + D T + Q(T,T) + kappa T
        self.kpart = [1 if d % 4 in (1, 2) else 0 for d in self.deg]
        self.blk = [self.kpart[i] * 2 + self.Ppar[i] for i in range(n)]
        self.cf = np.array([float(x) for x in self.c]); self.Df = np.array([[float(x) for x in rw] for rw in self.D])
        self.Qf = np.zeros((n, n, n))
        for k in range(n):
            for (a, b), v in self.Q[k].items():
                self.Qf[k, a, b] += float(v) / 2; self.Qf[k, b, a] += float(v) / 2
        self.Pf = np.array([[float(x) for x in rw] for rw in self.P]); self.AIf = np.array([[float(x) for x in rw] for rw in self.AI])
        PD = self.Pf @ self.Df; PA = self.Pf @ self.AIf
        i, j = np.unravel_index(np.abs(PA).argmax(), PA.shape)
        self.al = Fr((PD[i, j] - PD[j, i]) / PA[i, j]).limit_denominator(1000)
        assert np.abs(PD - PD.T - float(self.al) * PA).max() < 1e-12 * np.abs(PA).max(), 'PD - PD^t != al PA'
        self.PAf = PA
        self.sPDf = (PD + PD.T) / 2          # symmetric part of P D = P (D - al/2 A_I)
    # float system restricted to index list W
    def restrict(self, piv):
        ix = np.array(piv)
        return self.cf[ix], self.Df[np.ix_(ix, ix)], self.Qf[np.ix_(ix, ix, ix)]
    def Jfull(self, T, kap):
        return self.Df + 2 * np.einsum('kil,l->ki', self.Qf, T) + kap * np.eye(self.n)
    def K0f(self, T, kap):
        """float mass form: symmetric part of P H"""
        PH = self.Pf @ self.Jfull(T, kap)
        return (PH + PH.T) / 2, np.abs(PH - PH.T - float(self.al) * self.PAf).max()
    def Fx(self, T, kap):
        out = []
        nz = [i for i in range(self.n) if T[i] != 0]
        for k in range(self.n):
            v = self.c[k] + kap * T[k] + sum(self.D[k][i] * T[i] for i in nz if self.D[k][i] != 0)
            for (a, b), co in self.Q[k].items():
                if T[a] != 0 and T[b] != 0: v += co * T[a] * T[b]
            out.append(v)
        return out
    def Jx(self, T, kap):
        J = [[self.D[k][i] for i in range(self.n)] for k in range(self.n)]
        for k in range(self.n):
            J[k][k] += kap
            for (a, b), co in self.Q[k].items():
                if T[b] != 0: J[k][a] += co * T[b]
                if T[a] != 0: J[k][b] += co * T[a]
        return J
    def K0x(self, T, kap):
        """exact: K0 = P H - (al/2) P A_I ; returns K0, PA (lists of Fractions); asserts exact symmetry"""
        n = self.n; H = self.Jx(T, kap)
        PH = matmul(self.P, H); PA = matmul(self.P, self.AI)
        K0 = [[PH[i][j] - self.al / 2 * PA[i][j] for j in range(n)] for i in range(n)]
        assert all(K0[i][j] == K0[j][i] for i in range(n) for j in range(i)), 'K0 not symmetric'
        assert all(PA[i][j] == -PA[j][i] for i in range(n) for j in range(i + 1)), 'PA not antisymmetric'
        return K0, PA

def matmul(A, B):
    n = len(A); m = len(B[0])
    nz = [[(j, B[k][j]) for j in range(m) if B[k][j] != 0] for k in range(len(B))]
    C = [[Fr(0)] * m for _ in range(n)]
    for i in range(n):
        row = C[i]
        for k, a in enumerate(A[i]):
            if a != 0:
                for j, b in nz[k]: row[j] += a * b
    return C

def newton_float(cW, DW, QW, T, kap, it=60, tol=1e-13):
    for _ in range(it):
        F = cW + DW @ T + np.einsum('kil,i,l->k', QW, T, T) + kap * T
        J = DW + 2 * np.einsum('kil,l->ki', QW, T) + kap * np.eye(len(T))
        dT = np.linalg.solve(J, F); T = T - dT
        if np.abs(dT).max() < tol * (1 + np.abs(T).max()): return T, True
    return T, False

def newton_mp(M, piv, T0, kap, dps=70):
    """Newton on W in mpmath with EXACT rational coefficient tables. returns list of mp values (len 59), last |dT|, residual"""
    mp.mp.dps = dps
    m = len(piv); idx = {p: a for a, p in enumerate(piv)}
    c = [mp.mpf(M.c[p].numerator) / M.c[p].denominator for p in piv]
    def q(x): return mp.mpf(x.numerator) / x.denominator
    Dm = mp.matrix(m, m)
    for a, p in enumerate(piv):
        for b, p2 in enumerate(piv):
            if M.D[p][p2] != 0: Dm[a, b] = q(M.D[p][p2])
    Ql = [[(idx[a], idx[b], q(v)) for (a, b), v in M.Q[p].items() if a in idx and b in idx] for p in piv]
    T = mp.matrix([mp.mpf(float(x)) for x in T0]); kap = mp.mpf(Fr(kap).numerator) / Fr(kap).denominator; last = None
    def F(T):
        v = mp.matrix(m, 1)
        DT = Dm * T
        for k in range(m):
            s = c[k] + DT[k] + kap * T[k]
            for a, b, co in Ql[k]: s += co * T[a] * T[b]
            v[k] = s
        return v
    for it in range(12):
        Fv = F(T)
        J = Dm.copy()
        for k in range(m):
            J[k, k] += kap
            for a, b, co in Ql[k]:
                J[k, a] += co * T[b]; J[k, b] += co * T[a]
        dT = mp.lu_solve(J, Fv); T = T - dT
        last = max(abs(x) for x in dT)
        if last < mp.mpf(10) ** (-(dps - 12)): break
    res = max(abs(x) for x in F(T))
    return [T[i] for i in range(m)], last, res

def to_dyadic(Tmp, bits):
    return [Fr(int(mp.nint(x * mp.mpf(2) ** bits)), 2 ** bits) for x in Tmp]

def inertia_exact(K):
    """exact inertia of a symmetric rational matrix (list of lists of Fraction) by fraction-free symmetric elimination with
    a random integer congruence so that leading minors are generically non-zero; signs of consecutive leading minors."""
    n = len(K)
    L = 1
    for rw in K:
        for x in rw: L = L * x.denominator // math.gcd(L, x.denominator)
    A = [[int(x * L) for x in rw] for rw in K]
    rng = random.Random(681)
    for attempt in range(5):
        if attempt:
            U = [[(1 if i == j else (rng.randint(-2, 2) if j < i else 0)) for j in range(n)] for i in range(n)]
            B = [[sum(U[i][k] * A[k][j] for k in range(n)) for j in range(n)] for i in range(n)]
            Am = [[sum(B[i][k] * U[j][k] for k in range(n)) for j in range(n)] for i in range(n)]
        else: Am = [row[:] for row in A]
        # Bareiss: leading principal minors
        Mx = [row[:] for row in Am]; prev = 1; minors = []; ok = True
        for k in range(n):
            if Mx[k][k] == 0: ok = False; break
            minors.append(Mx[k][k])
            for i in range(k + 1, n):
                for j in range(k + 1, n):
                    Mx[i][j] = (Mx[i][j] * Mx[k][k] - Mx[i][k] * Mx[k][j]) // prev
            prev = Mx[k][k]
        if ok:
            neg = 0; s = 1
            for d in minors:
                sd = 1 if d > 0 else -1
                if sd != s: neg += 1
                s = sd
            return n - neg, neg, 0
    return None

def nullspace_exact(A):
    """rational nullspace (list of vectors) of a rational matrix (list of lists)"""
    n = len(A[0]); M = [list(r) for r in A]; piv = []; r = 0
    for c in range(n):
        p = next((i for i in range(r, len(M)) if M[i][c] != 0), None)
        if p is None: continue
        M[r], M[p] = M[p], M[r]; pv = M[r][c]; M[r] = [x / pv for x in M[r]]
        for i in range(len(M)):
            if i != r and M[i][c] != 0:
                f = M[i][c]; M[i] = [x - f * y for x, y in zip(M[i], M[r])]
        piv.append(c); r += 1
        if r == len(M): break
    free = [c for c in range(n) if c not in piv]; ns = []
    for f in free:
        v = [Fr(0)] * n; v[f] = Fr(1)
        for i, pc in enumerate(piv): v[pc] = -M[i][f]
        ns.append(v)
    return ns

def block_analysis(K0, PA, ix, dps=50, want_z=True):
    """K0, PA exact (Fractions) full matrices; ix index list of one block. returns dict."""
    Kb = [[K0[i][j] for j in ix] for i in ix]; Ab = [[PA[i][j] for j in ix] for i in ix]
    nb = len(ix)
    inK = inertia_exact(Kb)
    Z = nullspace_exact(Ab)
    kz = len(Z)
    KZ = [[sum(Z[a][i] * Kb[i][j] * Z[b][j] for i in range(nb) for j in range(nb) if Z[a][i] != 0 and Z[b][j] != 0) for b in range(kz)] for a in range(kz)]
    inZ = inertia_exact(KZ) if kz else (0, 0, 0)
    out = dict(n=nb, rankA=nb - kz, inK=inK, inZ=inZ)
    if inK and inZ: out['index'] = (inK[0] - inZ[0], inK[1] - inZ[1])
    if want_z:
        mp.mp.dps = dps
        def q(x): return mp.mpf(x.numerator) / x.denominator
        Km = mp.matrix([[q(x) for x in rw] for rw in Kb]); Am = mp.matrix([[q(x) for x in rw] for rw in Ab])
        # W = {x : Z^t K x = 0}: exact nullspace of Z^t K
        ZK = [[sum(Z[a][i] * Kb[i][j] for i in range(nb) if Z[a][i] != 0) for j in range(nb)] for a in range(kz)]
        Wv = nullspace_exact(ZK) if kz else [[Fr(int(i == j)) for j in range(nb)] for i in range(nb)]
        Wm = mp.matrix([[q(x) for x in v] for v in Wv]).T            # nb x N
        S = Wm.T * Km * Wm; Ap = Wm.T * Am * Wm
        es = mp.eigsy((S + S.T) / 2, eigvals_only=True)
        out['inS_mp'] = (sum(1 for x in es if x > 0), sum(1 for x in es if x < 0))
        Mm = -mp.inverse(Ap) * S
        ev = mp.eig(Mm, left=False, right=False)
        z = [e * e for e in ev]
        tol = mp.mpf(10) ** (-(dps // 2))
        zs = sorted(z, key=lambda t: (mp.re(t), mp.im(t)))
        # each z appears twice (s and -s): pair up
        uniq = []
        used = [False] * len(zs)
        for i in range(len(zs)):
            if used[i]: continue
            j = min((j for j in range(len(zs)) if j != i and not used[j]), key=lambda j: abs(zs[j] - zs[i]))
            used[i] = used[j] = True; uniq.append((zs[i] + zs[j]) / 2)
            out['pairgap'] = max(out.get('pairgap', 0), float(abs(zs[i] - zs[j]) / (1 + abs(zs[i]))))
        neg = sum(1 for t in uniq if abs(mp.im(t)) < tol * (1 + abs(t)) and mp.re(t) < 0)
        pos = sum(1 for t in uniq if abs(mp.im(t)) < tol * (1 + abs(t)) and mp.re(t) > 0)
        out['z'] = uniq; out['zneg'] = neg; out['zpos'] = pos; out['znonreal'] = len(uniq) - neg - pos
        out['minabs_eigK'] = float(min(abs(x) for x in mp.eigsy(Km, eigvals_only=True)))
    return out

def float_index(M, T216, kap, tol=1e-9):
    """float: per block (inK, inZ, index) ; uses SVD kernel of PA_b"""
    K0, dev = M.K0f(T216, kap); res = {}
    for b in range(4):
        ix = [i for i in range(M.n) if M.blk[i] == b]
        Kb = K0[np.ix_(ix, ix)]; Ab = M.PAf[np.ix_(ix, ix)]
        e = np.linalg.eigvalsh(Kb); u, s, vt = np.linalg.svd(Ab); rk = int((s > 1e-9 * s[0]).sum()); Z = vt[rk:].T
        ez = np.linalg.eigvalsh(Z.T @ Kb @ Z)
        res[b] = ((int((e > 0).sum()), int((e < 0).sum())), (int((ez > 0).sum()), int((ez < 0).sum())), (int((e > 0).sum() - (ez > 0).sum()), int((e < 0).sum() - (ez < 0).sum())),
                  float(np.abs(e).min()), float(np.abs(ez).min()), rk)
    return res

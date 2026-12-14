"""x680 library: exact quadratic systems on the 216 Aff(4)-invariants (lambda = 1/2) for the member O_r = (1 + r Om^) E3A.
   Upsilon(T) = c + D T + Q(T,T) + kappa T            (printed equation)
   G(T)       = c + D T + (1/3) N(T) + kappa T        (Euler-Lagrange expression of the action; N = P-gradient of <T,Q(T,T)>)
   G_red(T)   = c + (1/2)(D + D^dag) T + (1/3)N(T) + kappa T   (gradient of the REDUCED functional; not the field equation)
Quadratic maps are stored as lists of dicts  (a,b), a<=b -> coefficient of x_a x_b."""
import sys, pickle, math, os
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672')
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x666')
from fractions import Fraction as Fr
import numpy as np
HERE = '/tmp/claude-1000/s/072839315055/scratchpad/x680/'
X672 = '/tmp/claude-1000/s/072839315055/scratchpad/x672/'
X673 = '/tmp/claude-1000/s/072839315055/scratchpad/x673/'


def rtag(r):
    r = Fr(r); return ('m' if r < 0 else '') + '%d_%d' % (abs(r.numerator), r.denominator)


def inv_q(M):
    n = len(M); A = [list(map(Fr, M[i])) + [Fr(int(i == j)) for j in range(n)] for i in range(n)]
    for c in range(n):
        p = next(i for i in range(c, n) if A[i][c] != 0)
        A[c], A[p] = A[p], A[c]
        pv = A[c][c]; A[c] = [x / pv for x in A[c]]
        for i in range(n):
            if i != c and A[i][c] != 0:
                f = A[i][c]; Ac = A[c]; A[i] = [x - f * y if y != 0 else x for x, y in zip(A[i], Ac)]
    return [row[n:] for row in A]


def build_member(r, log=print):
    import poly
    r = Fr(r)
    SA = poly.Sys('1_2', 'E3A'); n = SA.n
    ex = pickle.load(open(X673 + 'inv216_extra.pkl', 'rb')); Gp = ex['Gp']; deg = [int(x) for x in ex['deg']]
    if r != 0:
        SO = poly.Sys('1_2', 'OmE3A'); f = r / 48
        c = [SA.c[k] + f * SO.c[k] for k in range(n)]
        D = [[SA.M[k][i] + f * SO.M[k][i] for i in range(n)] for k in range(n)]
        Q = []
        for k in range(n):
            d = dict(SA.Qx[k])
            for ab, v in SO.Qx[k].items():
                d[ab] = d.get(ab, Fr(0)) + f * v
            Q.append({ab: v for ab, v in d.items() if v != 0})
        AI = [[ex['AI']['E3A'][k][i] + f * ex['AI']['OmE3A'][k][i] for i in range(n)] for k in range(n)]
    else:
        c = list(SA.c); D = [list(rw) for rw in SA.M]; Q = [dict(q) for q in SA.Qx]; AI = [list(rw) for rw in ex['AI']['E3A']]
    # P inverse (block diagonal by degree)
    Pinv = [[Fr(0)] * n for _ in range(n)]
    for d_ in sorted(set(deg)):
        ix = [i for i in range(n) if deg[i] == d_]
        assert all(Gp[i][j] == 0 for i in ix for j in range(n) if deg[j] != d_)
        bi = inv_q([[Gp[i][j] for j in ix] for i in ix])
        for a, i in enumerate(ix):
            for b, j in enumerate(ix): Pinv[i][j] = bi[a][b]
    Prow = [[(j, Gp[k][j]) for j in range(n) if Gp[k][j] != 0] for k in range(n)]
    # cubic form c3 = sum_k (P T)_k Q_k(T):  gradient_m = sum_k P_mk Q_k(T)  +  R_m(T),
    #   R_m = sum_k (PT)_k dQ_k/dT_m = sum_{k,(a,b)} co * sum_j P_kj T_j * (delta_am T_b + delta_bm T_a)
    R = [dict() for _ in range(n)]
    def addq(d, a, b, v):
        key = (a, b) if a <= b else (b, a)
        d[key] = d.get(key, 0) + v
    for k in range(n):
        for (a, b), co in Q[k].items():
            for j, pkj in Prow[k]:
                v = co * pkj
                addq(R[a], j, b, v); addq(R[b], j, a, v)
    # N = Q + Pinv R
    N = []
    for k in range(n):
        d = dict(Q[k])
        for m in range(n):
            pv = Pinv[k][m]
            if pv != 0:
                for ab, v in R[m].items(): d[ab] = d.get(ab, 0) + pv * v
        N.append({ab: v for ab, v in d.items() if v != 0})
    log('member r = %s built: nnz Q %d, N %d' % (r, sum(len(q) for q in Q), sum(len(q) for q in N)))
    meta = SA.meta
    return dict(r=r, n=n, c=c, D=D, Q=Q, N=N, AI=AI, P=Gp, Pinv=Pinv, deg=deg, meta=meta,
                leg=[int(m['leg']) for m in meta], Ppar=[int(m['P']) for m in meta])


def load_member(r, log=print):
    fn = HERE + 'member_%s.pkl' % rtag(r)
    if os.path.exists(fn): return pickle.load(open(fn, 'rb'))
    d = build_member(r, log); pickle.dump(d, open(fn, 'wb')); return d


class QSys:
    """F(T) = c + M T + Qd(T,T) + kappa T ; exact + float.  Qd: list of dicts (a<=b) -> coefficient of x_a x_b."""
    def __init__(self, c, M, Qd, name=''):
        self.c = list(c); self.M = [list(rw) for rw in M]; self.Q = Qd; self.m = self.n = m = len(c); self.name = name
        self.cf = np.array([float(x) for x in c]); self.Mf = np.array([[float(x) for x in rw] for rw in M])
        self.Qf = np.zeros((m, m, m))
        for k in range(m):
            for (a, b), v in Qd[k].items():
                self.Qf[k, a, b] += float(v) / 2; self.Qf[k, b, a] += float(v) / 2
    def F(self, T, kap): return self.cf + self.Mf @ T + np.einsum('kil,i,l->k', self.Qf, T, T, optimize=True) + kap * T
    def J(self, T, kap): return self.Mf + 2 * np.einsum('kil,l->ki', self.Qf, T) + kap * np.eye(self.m)
    def Fx(self, T, kap):
        out = []
        nz = [i for i in range(self.m) if T[i] != 0]
        for k in range(self.m):
            v = self.c[k] + kap * T[k] + sum(self.M[k][i] * T[i] for i in nz if self.M[k][i] != 0)
            for (a, b), co in self.Q[k].items():
                if T[a] != 0 and T[b] != 0: v += co * T[a] * T[b]
            out.append(v)
        return out
    def Jx(self, T, kap):
        J = [[self.M[k][i] for i in range(self.m)] for k in range(self.m)]
        for k in range(self.m):
            J[k][k] += kap
            for (a, b), co in self.Q[k].items():
                if T[b] != 0: J[k][a] += co * T[b]
                if T[a] != 0: J[k][b] += co * T[a]
        return J
    def Qx(self, u, v):
        """exact symmetric bilinear Q(u,v) with Q(u,u) = quadratic map; u, v lists"""
        out = []
        for k in range(self.m):
            acc = Fr(0)
            for (a, b), co in self.Q[k].items():
                if a == b: acc += co * u[a] * v[a]
                else: acc += co * (u[a] * v[b] + u[b] * v[a]) / 2
            out.append(acc)
        return out


def systems(mb):
    """returns (Upsilon system, G system, G_red system) on the 216"""
    n = mb['n']; third = Fr(1, 3)
    U = QSys(mb['c'], mb['D'], mb['Q'], 'Upsilon')
    G = QSys(mb['c'], mb['D'], [{ab: v * third for ab, v in q.items()} for q in mb['N']], 'G')
    P = mb['P']; Pinv = mb['Pinv']; D = mb['D']
    # D^dag = Pinv D^t P
    PD = matmul(P, D); Ddag = matmul(Pinv, transpose(PD))
    Dh = [[(D[i][j] + Ddag[i][j]) / 2 for j in range(n)] for i in range(n)]
    Gr = QSys(mb['c'], Dh, G.Q, 'G_red')
    return U, G, Gr


def transpose(A): return [list(x) for x in zip(*A)]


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


def restrict(S, piv, rows=None):
    """restriction of a QSys to a COORDINATE subspace (indices piv) that is stable (caller checks)."""
    idx = {p: a for a, p in enumerate(piv)}
    c = [S.c[p] for p in piv]; M = [[S.M[p][q] for q in piv] for p in piv]
    Q = [{(idx[a], idx[b]): v for (a, b), v in S.Q[p].items() if a in idx and b in idx} for p in piv]
    return QSys(c, M, Q, S.name + '|W')


def stable_closure(S, log=print):
    """smallest linear subspace containing c and stable under M and the bilinear Q; exact.
    Step 1: support closure (a coordinate subspace that contains the answer). Step 2: exact echelon closure inside it."""
    import hom
    n = S.n
    supp = set(i for i in range(n) if S.c[i] != 0)
    while True:
        new = set()
        for k in range(n):
            if k in supp: continue
            if any(S.M[k][i] != 0 for i in supp) or any(a in supp and b in supp for (a, b) in S.Q[k]): new.add(k)
        if not new: break
        supp |= new
    sup = sorted(supp); R = restrict(S, sup); m = R.m
    E = hom.Echelon(); vecs = []
    def add(u):
        if any(x != 0 for x in u) and E.add(list(u)): vecs.append(list(u)); return True
        return False
    add(R.c)
    done_lin = 0; done_pairs = set()
    while True:
        mm_ = len(vecs); grew = False
        for a in range(done_lin, mm_):
            u = vecs[a]; nzu = [i for i in range(m) if u[i] != 0]
            grew |= add([sum(R.M[k][i] * u[i] for i in nzu if R.M[k][i] != 0) for k in range(m)])
        done_lin = mm_
        for a in range(mm_):
            for b in range(a, mm_):
                if (a, b) in done_pairs: continue
                done_pairs.add((a, b)); grew |= add(R.Qx(vecs[a], vecs[b]))
        if len(vecs) == mm_ and not grew: break
        if len(vecs) == m: break
        log('   growing: dim %d of support %d' % (len(vecs), m))
    piv = list(E.piv); order = np.argsort(piv)
    rows = []
    for i in order:
        rw = [Fr(0)] * n
        for a, x in enumerate(E.rows[i]): rw[sup[a]] = x
        rows.append(rw)
    return [sup[piv[i]] for i in order], rows

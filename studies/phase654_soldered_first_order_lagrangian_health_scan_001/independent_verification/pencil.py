"""Pencil construction and local analysis (own code)."""
from cl import *
import sympy
from sympy import QQ, Symbol, Poly, factor_list
from sympy.polys.matrices import DomainMatrix

def DM(rows):
    return DomainMatrix([[QQ(x.numerator, x.denominator) for x in r] for r in rows], (len(rows), len(rows[0]) if rows else 0), QQ)

def rank(rows):
    return DM(rows).rank()

def nullspace(rows):
    ns = DM(rows).nullspace().to_Matrix()
    return [[Fr(int(x.p), int(x.q)) for x in ns.row(i)] for i in range(ns.rows)]

HIDX = [(a, b) for a in range(N) for b in range(a, N)]

def hbasis(k):
    a, b = HIDX[k]
    h = [[Fr(0)] * N for _ in range(N)]
    h[a][b] = h[b][a] = Fr(1)
    return h

def build(A, op, grades, kappa=Fr(1)):
    """returns labels, G (nt x nt), Aanti[mu] (nt x nt real antisym), Emn[(mu,nu)] (nt x 10)
    L2 = 1/2 g(T,O(dT)) + g(T,O(Riem(h))) + kappa/2 g(T,T)"""
    labels, forms = one_form_basis(A, grades)
    nt = len(labels)
    G = [[g1(A, forms[i], forms[k]) for k in range(nt)] for i in range(nt)]
    Gd = [G[i][i] for i in range(nt)]
    for i in range(nt):
        for k in range(nt):
            assert i == k or G[i][k] == 0
    # dual coordinates: g(b_i, X) = Gd_i * coord_i(X)
    def pair_coords(X):
        c = coords(A, X, labels_all)
        return c
    labels_all, forms_all = one_form_basis(A, range(5))
    idx_all = {l: i for i, l in enumerate(labels_all)}
    Gall = [g1(A, f, f) for f in forms_all]
    sel = [idx_all[l] for l in labels]
    K = []
    for mu in range(N):
        Kmu = [[Fr(0)] * nt for _ in range(nt)]
        for k in range(nt):
            out = op(wedge_dx(mu, forms[k]))
            c = coords(A, out, labels_all)
            for i in range(nt):
                Kmu[i][k] = Gall[sel[i]] * c[sel[i]]
        K.append(Kmu)
    Aanti = [[[(K[mu][i][k] - K[mu][k][i]) / 2 for k in range(nt)] for i in range(nt)] for mu in range(N)]
    Ksym = [[[(K[mu][i][k] + K[mu][k][i]) / 2 for k in range(nt)] for i in range(nt)] for mu in range(N)]
    E = {}
    leak = 0
    for mu in range(N):
        for nu in range(mu, N):
            # coefficient of xi_mu xi_nu: polarisation
            def Eat(xi):
                M = [[Fr(0)] * 10 for _ in range(nt)]
                lk = 0
                for k in range(10):
                    out = op(riem_lin(A, hbasis(k), xi))
                    c = coords(A, out, labels_all)
                    for i in range(nt):
                        M[i][k] = Gall[sel[i]] * c[sel[i]]
                return M
            e = [Fr(0)] * N
            if mu == nu:
                e[mu] = Fr(1)
                E[(mu, nu)] = Eat(e)
            else:
                e[mu] = Fr(1); e[nu] = Fr(1)
                M = Eat(e)
                E[(mu, nu)] = M  # fix below
    for mu in range(N):
        for nu in range(mu + 1, N):
            M = E[(mu, nu)]
            E[(mu, nu)] = [[M[i][k] - E[(mu, mu)][i][k] - E[(nu, nu)][i][k] for k in range(10)] for i in range(nt)]
    return dict(labels=labels, G=G, A=Aanti, Ksym=Ksym, E=E, nt=nt, kappa=kappa, alg=A)

def pencil_coeffs(B, a, b, with_h=True, extra_hh=None):
    """xi = a + w b (lists). Returns list of real symmetric coefficient matrices [P0,P1,P2] of the
    congruence-transformed Hermitian pencil. Congruence: odd-grade T comps and h multiplied by i."""
    A = B['alg']; nt = B['nt']; labels = B['labels']
    odd = [A.grade[m] % 2 == 1 for (j, m) in labels]
    n = nt + (10 if with_h else 0)
    P = [[[Fr(0)] * n for _ in range(n)] for _ in range(3)]
    # TT: i xi_mu A_mu + kappa G ; after congruence D^dagger (iA) D : entry (i,k): conj(d_i) * i A_ik * d_k
    for i in range(nt):
        P[0][i][i] += B['kappa'] * B['G'][i][i]
        for k in range(nt):
            for mu in range(N):
                v = B['A'][mu][i][k]
                if v == 0:
                    continue
                # conj(d_i) * i * d_k must be real
                if odd[i] and not odd[k]:
                    f = Fr(1)    # (-i)*i*1
                elif (not odd[i]) and odd[k]:
                    f = Fr(-1)   # 1*i*i
                else:
                    raise AssertionError('kinetic term couples equal parity: pencil not real after congruence')
                P[0][i][k] += f * a[mu] * v
                P[1][i][k] += f * b[mu] * v
    if with_h:
        for (mu, nu), M in B['E'].items():
            c0 = a[mu] * a[nu]; c1 = a[mu] * b[nu] + b[mu] * a[nu]; c2 = b[mu] * b[nu]
            for i in range(nt):
                for k in range(10):
                    v = M[i][k]
                    if v == 0:
                        continue
                    assert odd[i], 'h couples to even-grade T'
                    # conj(d_i)*E*d_h = (-i)*E*(i) = E
                    for o, c in enumerate((c0, c1, c2)):
                        P[o][i][nt + k] += c * v
                        P[o][nt + k][i] += c * v
    for o in range(3):
        for i in range(n):
            for k in range(n):
                assert P[o][i][k] == P[o][k][i]
    return P

def peval(P, w):
    n = len(P[0])
    return [[sum(P[o][i][k] * w ** o for o in range(len(P))) for k in range(n)] for i in range(n)]

def toeplitz(P, w0, depth):
    """block Toeplitz of Taylor coefficients at w0"""
    n = len(P[0])
    d = len(P) - 1
    # Taylor coeffs at w0
    from math import comb
    C = []
    for j in range(d + 1):
        C.append([[sum(P[o][i][k] * comb(o, j) * w0 ** (o - j) for o in range(j, d + 1)) for k in range(n)] for i in range(n)])
    Z = [[Fr(0)] * n for _ in range(n)]
    rows = []
    for r in range(depth):
        for i in range(n):
            row = []
            for c in range(depth):
                blk = C[r - c] if 0 <= r - c <= d else Z
                row += blk[i]
            rows.append(row)
    return rows, C

def local_structure(P, w0, generic_kernel, maxdepth=4):
    """partial multiplicities at w0: returns dict with kernel dim, number of chains of length>=k"""
    n = len(P[0])
    res = {}
    prev = 0
    ge = []
    for d in range(1, maxdepth + 1):
        rows, C = toeplitz(P, w0, d)
        kd = n * d - rank(rows)
        ge.append(kd - prev - generic_kernel)
        prev = kd
        if ge[-1] == 0:
            break
    res['kernel'] = ge[0] + generic_kernel
    res['chains_ge'] = ge
    return res

def inertia(M):
    """inertia (p,q,z) of a real symmetric rational matrix by exact LDL^T with pivoting (congruence)."""
    n = len(M)
    M = [row[:] for row in M]
    p = q = 0
    active = list(range(n))
    while active:
        # find nonzero diagonal
        piv = None
        for i in active:
            if M[i][i] != 0:
                piv = i
                break
        if piv is None:
            found = None
            for x in active:
                for y in active:
                    if x < y and M[x][y] != 0:
                        found = (x, y)
                        break
                if found:
                    break
            if not found:
                break
            x, y = found
            # add row/col y to x : makes M[x][x] = 2 M[x][y] != 0
            for k in range(n):
                M[x][k] += M[y][k]
            for k in range(n):
                M[k][x] += M[k][y]
            piv = x
        d = M[piv][piv]
        if d > 0:
            p += 1
        else:
            q += 1
        active.remove(piv)
        col = [M[i][piv] for i in range(n)]
        for i in active:
            if col[i] == 0:
                continue
            f = col[i] / d
            for k in active:
                M[i][k] -= f * col[k]
        for i in active:
            M[i][piv] = Fr(0); M[piv][i] = Fr(0)
    return (p, q, n - p - q)

def restrict(M, V):
    """V^T M V for list of vectors V"""
    n = len(M)
    MV = [[sum(M[i][k] * v[k] for k in range(n) if v[k] != 0) for i in range(n)] for v in V]
    return [[sum(u[i] * mv[i] for i in range(n) if u[i] != 0) for mv in MV] for u in V]

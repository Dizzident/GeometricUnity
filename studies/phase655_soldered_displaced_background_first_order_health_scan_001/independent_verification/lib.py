"""Independent verifier (phase655), 4D analogue Cl(1,3), own conventions.
eta = diag(+,-,-,-). gamma matrices: explicit 4x4 Dirac representation (exact small Gaussian integers in complex128).
Omega = i g0 g1 g2 g3 (Omega^2 = +1, anticommutes with every gamma_a, lies in the real form).
Real form u(2,2): f_J = phase(|J|) e_J, phase 1 for grades 1,2, i for grades 0,3,4.
Pairing on algebra: <X,Y> = -Re Tr(XY)/4.  One-forms: <S,T> = eta^{ab} <S_a,T_b>.
Brackets C(X,Y)=XY-YX, A(X,Y)=i(XY+YX).
"""
import numpy as np, itertools
from fractions import Fraction as Fr

N = 4
eta = np.array([1, -1, -1, -1])
I2 = np.eye(2); Z2 = np.zeros((2, 2))
sx = np.array([[0, 1], [1, 0]], dtype=complex); sy = np.array([[0, -1j], [1j, 0]]); sz = np.array([[1, 0], [0, -1]], dtype=complex)
g = [np.block([[I2, Z2], [Z2, -I2]]).astype(complex)] + [np.block([[Z2, s], [-s, Z2]]) for s in (sx, sy, sz)]
for a in range(4):
    for b in range(4):
        assert np.allclose(g[a] @ g[b] + g[b] @ g[a], 2 * (eta[a] if a == b else 0) * np.eye(4))
gup = [eta[a] * g[a] for a in range(4)]
ONE = np.eye(4, dtype=complex)
OM = 1j * g[0] @ g[1] @ g[2] @ g[3]
assert np.allclose(OM @ OM, ONE)
for a in range(4): assert np.allclose(OM @ g[a] + g[a] @ OM, 0)

masks = list(range(16))
grade = [bin(m).count('1') for m in masks]
def blade(m):
    X = ONE.copy()
    for a in range(4):
        if m >> a & 1: X = X @ g[a]
    return X
E = [blade(m) for m in masks]
phase = [1 if grade[m] in (1, 2) else 1j for m in masks]
Fb = [phase[m] * E[m] for m in masks]
Fb_inv = [np.linalg.inv(X) for X in Fb]

def rint(z):
    r = np.rint(z.real)
    assert abs(z.imag) < 1e-9 and abs(z.real - r) < 1e-9, z
    return int(r)

def coords(X, scale=1):
    """real coordinates of X in basis f_J times scale (asserts integer & real)"""
    return [rint(scale * np.trace(Fb_inv[m] @ X) / 4) for m in masks]

galg = np.array([[rint(-np.trace(Fb[i] @ Fb[j]) / 4) for j in masks] for i in masks])
assert np.array_equal(galg, np.diag(np.diag(galg))) and set(np.diag(galg)) <= {1, -1}
galg_d = np.diag(galg)

def brC(X, Y): return X @ Y - Y @ X
def brA(X, Y): return 1j * (X @ Y + Y @ X)
BR = {'C': brC, 'A': brA}

pairs = [(a, b) for a in range(4) for b in range(a + 1, 4)]
NT = 64; NF = 96
def tidx(a, J): return a * 16 + J
def fidx(p, J): return p * 16 + J

def tvec(T, scale=1):
    """T: list of 4 matrices -> 64 int vector"""
    v = []
    for a in range(4): v += coords(T[a], scale)
    return np.array(v, dtype=object)

def two_form_from_vec(v):
    F = [[np.zeros((4, 4), complex) for _ in range(4)] for _ in range(4)]
    for p, (a, b) in enumerate(pairs):
        X = sum(complex(v[fidx(p, J)]) * Fb[J] for J in masks if v[fidx(p, J)] != 0) if any(v[fidx(p, J)] != 0 for J in masks) else np.zeros((4, 4), complex)
        F[a][b] = X; F[b][a] = -X
    return F

def basis_two_form(p, J):
    F = [[np.zeros((4, 4), complex) for _ in range(4)] for _ in range(4)]
    a, b = pairs[p]
    F[a][b] = Fb[J]; F[b][a] = -Fb[J]
    return F

def fvec(F, scale=1):
    v = []
    for (a, b) in pairs: v += coords(F[a][b], scale)
    return np.array(v, dtype=object)

# ----- base operators (20): names and action on a two-form given as F[a][b] (lower frame indices)
def op_first(P, X):
    br = BR[X]
    def f(F):
        return [sum(br(P @ gup[b], F[j][b]) for b in range(4)) for j in range(4)]
    return f

def op_second(P, X2, Q, X3):
    b2 = BR[X2]; b3 = BR[X3]
    def f(F):
        S = sum(eta[a] * eta[b] * b3(Q @ g[a] @ g[b], F[a][b]) for (a, b) in pairs)
        return [b2(P @ g[j], S) for j in range(4)]
    return f

OPS = []   # (name, outer 'G'/'OG', func)
for Pn, P in (('G', ONE), ('OG', OM)):
    for X in 'CA':
        OPS.append((f'first[{Pn};{X}]', Pn, op_first(P, X)))
for Pn, P in (('G', ONE), ('OG', OM)):
    for X2 in 'CA':
        for Qn, Q in (('G2', ONE), ('iOG2', 1j * OM)):
            for X3 in 'CA':
                OPS.append((f'second[{Pn},{X2};{Qn},{X3}]', Pn, op_second(P, X2, Q, X3)))
NOPS = len(OPS)
NAMES = [o[0] for o in OPS]
def partner(k):
    """index of the operator with outer G <-> Omega G"""
    n = NAMES[k]
    n2 = n.replace('[OG', '[G') if '[OG' in n else n.replace('[G', '[OG', 1)
    return NAMES.index(n2)

G1 = np.array([eta[a] * galg_d[J] for a in range(4) for J in masks])  # diag pairing on one-forms

def build_ops():
    """W[k] : 64x96 integer matrix, W[k][i,q] = <b_i, O_k(B_q)>"""
    W = []
    for name, _, f in OPS:
        M = np.zeros((NT, NF), dtype=np.int64)
        for p in range(6):
            for J in masks:
                out = f(basis_two_form(p, J))
                v = tvec(out)
                M[:, fidx(p, J)] = [G1[i] * v[i] for i in range(NT)]
        W.append(M)
    return W

def build_wedge():
    """Wd[mu]: 96x64, (dx^mu ^ t)_{ab} = delta_mu,a t_b - delta_mu,b t_a"""
    Wd = [np.zeros((NF, NT), dtype=np.int64) for _ in range(4)]
    for mu in range(4):
        for p, (a, b) in enumerate(pairs):
            for J in masks:
                if a == mu: Wd[mu][fidx(p, J), tidx(b, J)] += 1
                if b == mu: Wd[mu][fidx(p, J), tidx(a, J)] -= 1
    return Wd

# algebra structure constants [f_I,f_J] = sum_K cc[I,J,K] f_K
cc = np.zeros((16, 16, 16), dtype=np.int64)
for I in masks:
    for J in masks:
        cc[I, J, :] = coords(brC(Fb[I], Fb[J]))

def build_bracket():
    """Br[q,i,j]: [T,U]_{ab} = [T_a,U_b] - [T_b,U_a], symmetric in (i,j)"""
    Br = np.zeros((NF, NT, NT), dtype=np.int64)
    for p, (a, b) in enumerate(pairs):
        for I in masks:
            for J in masks:
                for K in np.nonzero(cc[I, J])[0]:
                    Br[fidx(p, K), tidx(a, I), tidx(b, J)] += cc[I, J, K]
                    Br[fidx(p, K), tidx(b, I), tidx(a, J)] -= cc[I, J, K]
    assert np.array_equal(Br, Br.transpose(0, 2, 1))
    return Br

THETA = tvec([g[a] for a in range(4)])                 # theta = e^a gamma_a
OTHETA = tvec([OM @ g[a] for a in range(4)])           # Omega.theta
THETA = np.array([int(x) for x in THETA]); OTHETA = np.array([int(x) for x in OTHETA])

HIDX = [(a, b) for a in range(4) for b in range(a, 4)]
def hmat(k):
    a, b = HIDX[k]
    h = np.zeros((4, 4), dtype=object); h[:, :] = Fr(0)
    h[a, b] = Fr(1); h[b, a] = Fr(1)
    return h

def riem_lin(h, xi):
    """Fourier symbol (d -> i xi, so dd -> -xi xi) of the linearised Riemann tensor, all indices lower,
    R_abcd = 1/2 (d_b d_c h_ad + d_a d_d h_bc - d_a d_c h_bd - d_b d_d h_ac)"""
    R = np.zeros((4, 4, 4, 4), dtype=object)
    for a, b, c, d in itertools.product(range(4), repeat=4):
        R[a, b, c, d] = -Fr(1, 2) * (xi[b] * xi[c] * h[a, d] + xi[a] * xi[d] * h[b, c] - xi[a] * xi[c] * h[b, d] - xi[b] * xi[d] * h[a, c])
    return R

# F_cd = 1/4 R_abcd gamma^a gamma^b : as 96-vector, linear in R. Precompute coords of gamma^a gamma^b (a != b)
GG = {}
for a in range(4):
    for b in range(4):
        if a != b: GG[(a, b)] = coords(gup[a] @ gup[b])
def curv_vec(R):
    v = np.zeros(NF, dtype=object); v[:] = Fr(0)
    for p, (c, d) in enumerate(pairs):
        for a in range(4):
            for b in range(4):
                if a == b or R[a, b, c, d] == 0: continue
                cf = GG[(a, b)]
                for J in masks:
                    if cf[J]: v[fidx(p, J)] += Fr(1, 4) * R[a, b, c, d] * cf[J]
    return v

def scalar_curv(R):
    return sum(eta[a] * eta[b] * R[a, b, a, b] for a in range(4) for b in range(4))

def ricci(R):
    return np.array([[sum(eta[a] * R[a, b, a, d] for a in range(4)) for d in range(4)] for b in range(4)], dtype=object)

def const_curv_R(K=1):
    R = np.zeros((4, 4, 4, 4), dtype=object); R[...] = Fr(0)
    for a, b, c, d in itertools.product(range(4), repeat=4):
        R[a, b, c, d] = Fr(K) * (int(a == c) * eta[a] * int(b == d) * eta[b] - int(a == d) * eta[a] * int(b == c) * eta[b])
    return R

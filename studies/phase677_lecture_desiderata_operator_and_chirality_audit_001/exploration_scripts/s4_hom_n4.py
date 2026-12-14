"""x678 s4: dimension of Hom_so(Lam^2 (x) S, Lam^1 (x) S) for the Dirac spinor, n = 4 (signature (2,2)), brute force, exact rank.
Also chirality of the intertwiners."""
import numpy as np, itertools, sympy as sp
from gam import gammas
m = 2; n = 4; N = 4
G, eta, Om = gammas(m)
pairs = [(a, b) for a in range(n) for b in range(a + 1, n)]
def vecrep(c, d):   # action of 2 S_cd on lower-index one-form components t_k:  (rho t)_k = -2 (t_c eta_dk - t_d eta_ck)
    M = np.zeros((n, n), dtype=np.int64)
    M[d, c] += -2 * eta[d]; M[c, d] += 2 * eta[c]
    return M
def rep1(c, d):
    return np.kron(vecrep(c, d), np.eye(N, dtype=np.int64)) + np.kron(np.eye(n, dtype=np.int64), G[c] @ G[d])
def rep2(c, d):
    V = vecrep(c, d)
    M = np.zeros((len(pairs), len(pairs)), dtype=np.int64)
    for q, (a, b) in enumerate(pairs):
        # (rho F)_ab = sum_k V[a,k] F_kb + V[b,k] F_ak
        for k in range(n):
            for (coef, (u, v)) in ((V[a, k], (k, b)), (V[b, k], (a, k))):
                if coef == 0 or u == v: continue
                sg = 1
                if u > v: u, v = v, u; sg = -1
                M[q, pairs.index((u, v))] += sg * coef
    return np.kron(M, np.eye(N, dtype=np.int64)) + np.kron(np.eye(len(pairs), dtype=np.int64), G[c] @ G[d])
d1 = n * N; d2 = len(pairs) * N
rows = []
for (c, d) in pairs:
    R1 = rep1(c, d); R2 = rep2(c, d)
    # A: d1 x d2,  R1 A - A R2 = 0 ; vec(A) row-major: (R1 (x) I - I (x) R2^T)
    rows.append(np.kron(R1, np.eye(d2, dtype=np.int64)) - np.kron(np.eye(d1, dtype=np.int64), R2.T))
K = sp.Matrix(np.vstack(rows))
ns = K.nullspace()
print("n=4: dim Hom_so(2,2)(Lam^2 (x) S, Lam^1 (x) S) =", len(ns), " (unknowns %d, exact rational null space)" % (d1 * d2))
O1 = np.kron(np.eye(n, dtype=np.int64), Om); O2 = np.kron(np.eye(len(pairs), dtype=np.int64), Om)
fl = 0; pr = 0
for v in ns:
    A = np.array(v.tolist(), dtype=object).reshape(d1, d2)
    fl += int(not (O1.astype(object) @ A + A @ O2.astype(object)).any())
    pr += int(not (O1.astype(object) @ A - A @ O2.astype(object)).any())
print("   basis elements anticommuting with Om (chirality-flipping):", fl, "; commuting:", pr)
# the flip/preserve split of the whole space
Af = sp.Matrix(np.vstack(rows + [np.kron(O1, np.eye(d2, dtype=np.int64)) - np.kron(np.eye(d1, dtype=np.int64), O2.T)]))
print("   dimension of chirality-PRESERVING intertwiners:", len(Af.nullspace()))

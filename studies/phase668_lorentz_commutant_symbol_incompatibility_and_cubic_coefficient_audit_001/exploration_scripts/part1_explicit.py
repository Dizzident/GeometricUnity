"""Part 1 explicit: diagonal so(1,3) in so(14), G_lambda invariance, invariants in the Clifford algebra as explicit
elements (float kernel -> rational reconstruction -> EXACT integer verification), exact algebra structure."""
import sys, time, itertools, numpy as np, sympy, scipy.sparse as sp
from fractions import Fraction
from cl import Cl, popcount
lam_val = Fraction(sys.argv[1]) if len(sys.argv) > 1 else Fraction(1, 2)
tag = sys.argv[2] if len(sys.argv) > 2 else 'lam_half'
out = open(f'out_part1_explicit_{tag}.txt', 'w')
def P(*a):
    s = ' '.join(str(x) for x in a); print(s, flush=True); out.write(s + '\n'); out.flush()
# ---------- (a) embedding, symbolic lambda
lam = sympy.Symbol('lam')
eta = sympy.diag(1, -1, -1, -1)
def gen(r, s):   # (A_rs)^mu_nu = delta^mu_r eta_{s nu} - delta^mu_s eta_{r nu}
    A = sympy.zeros(4, 4)
    for nu in range(4):
        A[r, nu] += eta[s, nu]; A[s, nu] -= eta[r, nu]
    return A
gens4 = {(r, s): gen(r, s) for r in range(4) for s in range(r + 1, 4)}
for A in gens4.values(): assert (A.T * eta + eta * A).is_zero_matrix
def Glam(h, k, l=lam):
    ei = eta.inv()
    return (ei * h * ei * k).trace() - l * (ei * h).trace() * (ei * k).trace()
def Eij(i, j):
    h = sympy.zeros(4, 4); h[i, j] += 1; h[j, i] += 1
    return h if i != j else h / 2
symbasis_std = [Eij(i, j) for i in range(4) for j in range(i, 4)]
ok = True
for A in gens4.values():
    for h in symbasis_std:
        for k in symbasis_std:
            dh = -(A.T * h + h * A); dk = -(A.T * k + k * A)
            if sympy.expand(Glam(dh, k) + Glam(h, dk)) != 0: ok = False
P(f"(a) so(1,3) acts on the tangent 4 by v -> A v and on Sym^2 (metrics) by h -> -(A^T h + h A).")
P(f"    G_lam(h,k) = tr(eta^-1 h eta^-1 k) - lam tr(eta^-1 h) tr(eta^-1 k) is invariant for SYMBOLIC lam (all 6 generators, all 10x10 pairs): {ok}  [computed exactly]")
# orthogonal basis of Sym^2
D = lambda *d: sympy.diag(*d)
fib = [Eij(0, 1), Eij(0, 2), Eij(0, 3), Eij(1, 2), Eij(1, 3), Eij(2, 3), D(0, 1, -1, 0), D(0, 1, 1, -2), D(3, 1, 1, 1), D(1, -1, -1, -1)]
fnames = ['h01', 'h02', 'h03', 'h12', 'h13', 'h23', 'd1', 'd2', 'd3', 'eta']
Gm = sympy.Matrix(10, 10, lambda i, j: sympy.expand(Glam(fib[i], fib[j])))
assert Gm.is_diagonal()
P("    orthogonal basis of Sym^2 and norms:", {fnames[i]: Gm[i, i] for i in range(10)})
P("    => fibre signature (6,4) for lam > 1/4, (7,3) for lam < 1/4; with tangent (1,3): total (7,7) resp. (8,6). The so(1,3) matrices do not involve lam.")
lv = sympy.Rational(lam_val.numerator, lam_val.denominator)
qf = [Gm[i, i].subs(lam, lv) for i in range(10)]
# rescale eta vector to make norm an integer
scale = sympy.Integer(1)
if qf[9].q != 1: scale = sympy.Integer(qf[9].q); qf[9] = qf[9] * scale * scale
q = [1, -1, -1, -1] + [int(x) for x in qf]
P(f"    lambda = {lam_val}: Clifford norms q = {q}; signature ({sum(1 for x in q if x>0)},{sum(1 for x in q if x<0)})")
# 14x14 matrices of the diagonal generators in basis (e0..e3, fib...)
def coords_sym(h):   # coordinates of symmetric h in fib basis via G (lam-independent since so(1,3) preserves trace part separately; use lam=lv)
    return [Glam(h, fib[i], lv) / Glam(fib[i], fib[i], lv) for i in range(10)]
gens14 = {}
for key, A in gens4.items():
    M = sympy.zeros(14, 14)
    M[:4, :4] = A
    for c in range(10):
        dh = -(A.T * fib[c] + fib[c] * A)
        co = coords_sym(dh)
        for r in range(10): M[4 + r, 4 + c] = co[r]
    if scale != 1:   # basis vector 13 rescaled by 'scale'
        M[13, :] = M[13, :] / scale; M[:, 13] = M[:, 13] * scale
    gens14[key] = M
Q = sympy.diag(*q)
assert all((M.T * Q + Q * M).is_zero_matrix for M in gens14.values())
# commutation relations: closure
keys = list(gens14)
def comm(X, Y): return X * Y - Y * X
clos = True
for a in keys:
    for b in keys:
        C = comm(gens14[a], gens14[b])
        # must be an integer combination of generators: solve on the 4x4 block and compare on 14
        C4 = comm(gens4[a], gens4[b])
        rec = sympy.zeros(14, 14)
        for k in keys:
            coef = C4[k[0], k[1]] / gens4[k][k[0], k[1]]
            rec += coef * gens14[k]
        if not (C - rec).is_zero_matrix: clos = False
P(f"    the six 14x14 matrices preserve diag(q) and close into so(1,3) with the same structure constants as on the tangent 4: {clos}")
# ---------- Clifford algebra
cl = Cl(q); n = 14; N = cl.N; J = np.arange(N, dtype=np.int64); deg = popcount(J)
def spin_lift(M):
    """integer sparse matrix of 4*ad(S), S = (1/4) sum M^r_c gamma_r gamma^c ; also returns S as dict mask->Fraction"""
    S = {}
    for r in range(n):
        for c in range(n):
            if r == c or M[r, c] == 0: continue
            coef = Fraction(int(M[r, c].p), int(M[r, c].q)) / q[c] / 4
            m = (1 << r) | (1 << c); sg = 1 if r < c else -1
            S[m] = S.get(m, 0) + coef * sg
    return {m: v for m, v in S.items() if v != 0}
def ad_matrix(S, scale):
    rows = []; cols = []; vals = []
    for m, v in S.items():
        c = v * scale; assert c.denominator == 1
        d = cl.sign(m, J) - cl.sign(J, m)
        nz = d != 0
        rows.append((J ^ m)[nz]); cols.append(J[nz]); vals.append(int(c) * d[nz])
    return sp.csr_matrix((np.concatenate(vals), (np.concatenate(rows), np.concatenate(cols))), shape=(N, N), dtype=np.int64)
lifts = {k: spin_lift(M) for k, M in gens14.items()}
den = 1
for S in lifts.values():
    for v in S.values(): den = int(np.lcm(den, v.denominator))
ads = {k: ad_matrix(S, den) for k, S in lifts.items()}
# check [S, gamma_c] = sum_r M^r_c gamma_r (derivation property fixes the lift)
okl = True
for k, M in gens14.items():
    for c in range(n):
        v = np.zeros(N, dtype=np.int64); v[1 << c] = 1
        w = ads[k] @ v
        exp = np.zeros(N, dtype=object)
        for r in range(n): exp[1 << r] = M[r, c] * den
        if not all(sympy.Integer(int(w[i])) == exp[i] for i in range(N) if w[i] != 0 or exp[i] != 0): okl = False
P(f"    spin lift S(M) = (1/4) M^r_c gamma_r gamma^c satisfies [S(M), gamma_c] = sum_r M^r_c gamma_r for all six generators and all c: {okl}  (ad scaled by {den})")
# ---------- (c) invariants by degree
t0 = time.time()
inv_vecs = []; inv_deg = []
float_counts = []
for d in range(15):
    idx = np.where(deg == d)[0]; C = len(idx)
    blocks = [A[idx][:, idx] for A in ads.values()]
    for A, B in zip(ads.values(), blocks): assert abs(A[:, idx]).sum() == abs(B).sum()   # ad preserves degree
    St = sp.vstack(blocks).astype(np.float64)
    Nm = (St.T @ St).toarray()
    w, U = np.linalg.eigh(Nm)
    k = int((w < 1e-8 * max(1.0, w.max())).sum())
    float_counts.append(k)
    if k == 0: continue
    Z = U[:, :k].T.copy()
    # float RREF
    piv = []
    r = 0
    for c in range(C):
        if r == k: break
        p = r + np.argmax(abs(Z[r:, c]))
        if abs(Z[p, c]) < 1e-7: continue
        Z[[r, p]] = Z[[p, r]]; Z[r] /= Z[r, c]
        for rr in range(k):
            if rr != r: Z[rr] -= Z[rr, c] * Z[r]
        piv.append(c); r += 1
    for row in Z:
        fr = [Fraction(float(x)).limit_denominator(5000) if abs(x) > 1e-9 else Fraction(0) for x in row]
        L = 1
        for f in fr: L = L * f.denominator // np.gcd(L, f.denominator)
        iv = np.array([int(f * L) for f in fr], dtype=np.int64)
        full = np.zeros(N, dtype=np.int64); full[idx] = iv
        for A in ads.values(): assert not (A @ full).any(), "exact invariance check failed"
        inv_vecs.append(full); inv_deg.append(d)
exact_counts = [inv_deg.count(d) for d in range(15)]
P(f"(c) invariants in the Clifford algebra by degree: float-kernel count {float_counts}; EXACTLY verified independent invariants {exact_counts}, total {sum(exact_counts)}  [{time.time()-t0:.0f}s]")
X = np.array(inv_vecs)   # (32, N) integer
assert np.linalg.matrix_rank(X.astype(float)) == len(X)
m = len(X)
P("    number of monomials in each invariant:", [(d, int((x != 0).sum())) for d, x in zip(inv_deg, X)])
# ---------- algebra structure (exact)
def cmul(x, y):
    ix = np.nonzero(x)[0]; iy = np.nonzero(y)[0]
    I, Jm = np.meshgrid(ix, iy, indexing='ij')
    s = cl.sign(I, Jm)
    vals = (x[ix].astype(object)[:, None] * y[iy].astype(object)[None, :]) * s
    res = np.zeros(N, dtype=object)
    np.add.at(res, (I ^ Jm).ravel(), vals.ravel())
    return res
prod = [[cmul(X[i], X[j]) for j in range(m)] for i in range(m)]
T = sympy.Matrix(m, m, lambda i, j: sympy.Integer(int(prod[i][j][0])))    # scalar part of x_i x_j  (trace/128)
P(f"    trace form T_ij = scalar part(x_i x_j): symmetric {T == T.T}, det != 0: {T.det() != 0}")
Tinv = T.inv()
def coords(v):   # coordinates of an element of the invariant algebra in basis X
    b = sympy.Matrix(m, 1, lambda k, _: sympy.Integer(int(sum(int(a) * int(b_) * int(s) for a, b_, s in zip([0], [0], [0])))))
    return None
# scalar part of x_k * v for general v: use bilinear form B(x,v) = scalar(x v) = sum_J x_J v_J sign(J,J)
sJJ = cl.sign(J, J).astype(object)
def sc(x, v): return sympy.Integer(int(np.dot(x.astype(object) * sJJ, v)))
def coordvec(v):
    b = sympy.Matrix(m, 1, lambda k, _: sc(X[k], v))
    c = Tinv * b
    # exact reconstruction check
    rec = np.zeros(N, dtype=object)
    for k in range(m):
        if c[k] != 0: rec = rec + X[k].astype(object) * c[k]
    assert all(sympy.Integer(int(a)) == b_ if not isinstance(b_, sympy.Basic) else sympy.Integer(int(a)) == b_ for a, b_ in zip(v, rec)), "product left the span"
    return c
struct = [[coordvec(prod[i][j]) for j in range(m)] for i in range(m)]
P("    the 32 invariants close under Clifford multiplication (every product reconstructed exactly in the basis): True")
def signature(Mx):
    x = sympy.Symbol('x')
    cp = Mx.charpoly(x).all_coeffs()
    def var(co):
        co = [c for c in co if c != 0]
        return sum(1 for a, b in zip(co, co[1:]) if a * b < 0)
    pos = var(cp); neg = var([c * (-1) ** (len(cp) - 1 - i) for i, c in enumerate(cp)])
    zero = 0
    while cp[-1 - zero] == 0: zero += 1
    assert pos + neg + zero == Mx.shape[0]
    return pos, neg, zero
P(f"    signature of the trace form on the 32-dim commutant (pos, neg, zero): {signature(T)}   [M_2(C)^4 would give (16,16,0); M_2(R)^8 (24,8,0)]")
# commutator structure
adm = []
for i in range(m):
    A = sympy.zeros(m, m)
    for j in range(m):
        A[:, j] = struct[i][j] - struct[j][i]
    adm.append(A)
cent = sympy.Matrix.vstack(*[sympy.Matrix(m, m, lambda k, i: adm[i][k, j]) for j in range(m)]).nullspace()
P(f"    centre dimension: {len(cent)}")
Cb = sympy.Matrix.hstack(*cent)
Tc = Cb.T * T * Cb
P(f"    signature of the trace form on the centre: {signature(Tc)}   [C^4 gives (4,4,0); R^8 gives (8,0,0)]")
der = sympy.Matrix.hstack(*[adm[i][:, j] for i in range(m) for j in range(i + 1, m)])
P(f"    derived Lie algebra [A,A]: dimension {der.rank()}   [sl(2,C)^4 as a real Lie algebra: 24]")
# Killing form of derived algebra: signature (compact directions negative)
Db = sympy.Matrix.hstack(*der.columnspace())
kd = Db.shape[1]
Kil = sympy.Matrix(m, m, lambda i, j: (adm[i] * adm[j]).trace())
Kd = Db.T * Kil * Db
P(f"    Killing form restricted to [A,A]: signature {signature(Kd)}   [sl(2,C)^4 real: (12,12,0); su(2)^8 would be (0,24,0); sl(2,R)^8 (16,8,0)]")
# ---------- kinetic commutants
def comm_with_gammas(axes):
    rows = []
    for a in axes:
        g = np.zeros(N, dtype=np.int64); g[1 << a] = 1
        rows.append(np.array([(cmul(X[i], g) - cmul(g, X[i])) for i in range(m)], dtype=object))   # (m, N)
    Gr = sympy.zeros(m, m)
    for R in rows:
        Gr += sympy.Matrix(m, m, lambda i, j: sympy.Integer(int(np.dot(R[i], R[j]))))
    return Gr.nullspace()
k4 = comm_with_gammas(range(4)); k14 = comm_with_gammas(range(14))
P(f"(e) commutant of [diagonal Lorentz AND gamma(p) for all p in the tangent 4] inside End(128): dimension {len(k4)}")
P(f"    commutant of [diagonal Lorentz AND gamma(p) for all p in R^14]: dimension {len(k14)}  (scalars only if 1)")
B4 = sympy.Matrix.hstack(*k4)
P(f"    tangent-symbol commutant: trace-form signature {signature(B4.T * T * B4)}; degrees present: {sorted(set(inv_deg[i] for v in k4 for i in range(m) if v[i] != 0))}")
# its centre and derived algebra
sub_ad = [sum((v[i] * adm[i] for i in range(m)), sympy.zeros(m, m)) for v in k4]
sub_der = sympy.Matrix.hstack(*[sub_ad[i] * k4[j] for i in range(len(k4)) for j in range(i + 1, len(k4))])
P(f"    its derived Lie algebra has dimension {sub_der.rank()}  [gl(2,C) real: derived sl(2,C) of real dim 6]")
# invariance algebra of a Dirac bilinear psibar Gamma(p) psi : X with Xbar Gamma(p) + Gamma(p) X = 0, Xbar = anti-involution (reversion or Clifford conjugation)
for nm, sgn in (("reversion", lambda d: (-1) ** (d * (d - 1) // 2)), ("Clifford conjugation", lambda d: (-1) ** (d * (d + 1) // 2))):
    for axes, an in ((range(4), "tangent 4"), (range(14), "all 14")):
        Gr = sympy.zeros(m, m)
        for a in axes:
            g = np.zeros(N, dtype=np.int64); g[1 << a] = 1
            R = np.array([sgn(inv_deg[i]) * cmul(X[i], g) + cmul(g, X[i]) for i in range(m)], dtype=object)
            Gr += sympy.Matrix(m, m, lambda i, j: sympy.Integer(int(np.dot(R[i], R[j]))))
        nsp = Gr.nullspace()
        dd = 0
        if len(nsp) > 1:
            sa = [sum((v[i] * adm[i] for i in range(m)), sympy.zeros(m, m)) for v in nsp]
            dd = sympy.Matrix.hstack(*[sa[i] * nsp[j] for i in range(len(nsp)) for j in range(i + 1, len(nsp))]).rank()
        P(f"    Lie algebra {{X Lorentz-invariant : X^bar gamma_a + gamma_a X = 0, a in {an}}} with bar = {nm}: dimension {len(nsp)}, derived algebra dimension {dd}")
out.close()

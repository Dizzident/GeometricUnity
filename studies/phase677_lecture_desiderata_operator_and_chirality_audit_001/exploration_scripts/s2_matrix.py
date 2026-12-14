"""x678 s2: exact integer-matrix checks on the 128-dimensional spinor, signature (7,7)."""
import numpy as np, itertools, sys, random
from fractions import Fraction as Fr
from gam import gammas, rank_mod, null_mod, P1, P2
from sympy import isprime
assert isprime(P1) and isprime(P2)
m = 7; n = 14; N = 128
G, eta, Om = gammas(m)
Gu = [eta[a] * G[a] for a in range(n)]
I = np.eye(N, dtype=np.int64)
assert (Om @ Om == I).all()
assert all((G[a] @ Om == -Om @ G[a]).all() for a in range(n))
print("B0: gamma relations, Om^2 = 1, Om anticommutes with all generators: OK; Om diagonal:", (Om == np.diag(np.diag(Om))).all())
rng = np.random.default_rng(678)
random.seed(678)

def tri(j, a, b):
    return G[j] @ Gu[a] @ Gu[b]

# ---------------------------------------------------------------- B1 symbols on spinor-valued forms
def slash(p):
    return sum(int(p[a]) * Gu[a] for a in range(n))       # gamma^a p_a  (p lower)
def blocks(fn):
    return np.block([[fn(j, b) for b in range(n)] for j in range(n)])
def Mc(p):   # (c chi)_j = gamma^a chi_aj , chi = p ^ zeta
    ps = slash(p)
    return blocks(lambda j, b: (ps if j == b else 0 * I) - int(p[j]) * Gu[b])
def Mg(p):   # gamma_j gamma^{ab} chi_ab (a<b)
    ps = slash(p)
    return blocks(lambda j, b: G[j] @ (ps @ Gu[b] - eta[b] * int(p[b]) * I))
def ML(p):   # gamma_j^{ab} p_a zeta_b
    def f(j, b):
        acc = 0 * I
        if j == b: return acc
        for a in range(n):
            if a in (j, b) or p[a] == 0: continue
            acc = acc + int(p[a]) * tri(j, a, b)
        return acc
    return blocks(f)
def Dv(p):   # divergence symbol: p^j (.)_j
    return np.hstack([eta[j] * int(p[j]) * I for j in range(n)])
def D1(p):   # delta_1 symbol: psi -> p_j psi
    return np.vstack([int(p[j]) * I for j in range(n)])
omd = np.tile(np.diag(Om), n)          # diagonal of 1 (x) Om on the 1792 space
def OmL(M): return omd[:, None] * M      # (1 (x) Om) M
def OmR(M): return M * omd[None, :]      # M (1 (x) Om)
def times_d1(M, p):                      # M @ D1(p)
    return sum(int(p[b]) * M[:, b * N:(b + 1) * N] for b in range(n))
def dv_times(M, p):                      # Dv(p) @ M
    return sum(eta[j] * int(p[j]) * M[j * N:(j + 1) * N, :] for j in range(n))

ps_list = [rng.integers(-3, 4, size=n) for _ in range(3)]
ps_list.append(np.array([1] + [0] * 13)); ps_list.append(np.array([0] * 7 + [1] + [0] * 6))
print("B1: test momenta p.p:", [int(sum(eta[a] * p[a] ** 2 for a in range(n))) for p in ps_list])
ok_second = True; ok_ML = True; ok_chir = True; ok_rel = True
cols = []
for p in ps_list:
    mc, mg, ml = Mc(p), Mg(p), ML(p)
    for M in (mc, mg, OmL(mc), OmL(mg), ml):
        ok_second &= not times_d1(M, p).any()
    ok_ML &= not dv_times(ml, p).any()
    ok_chir &= (OmL(ml) == -OmR(ml)).all() and (OmL(mc) == -OmR(mc)).all() and (OmL(mg) == -OmR(mg)).all()
    ok_rel &= (ml == mg - mc).all() or (ml == mg + mc).all()
    rel_sign = "ML = Mg - Mc" if (ml == mg - mc).all() else ("ML = Mg + Mc" if (ml == mg + mc).all() else "none")
    cols.append(np.stack([dv_times(M, p).ravel() for M in (mc, OmL(mc), mg, OmL(mg))], axis=1))
    print("   .. momentum done", rel_sign); sys.stdout.flush()
print("   P4a: shiab_S(p ^ p psi) = 0 for c, g, Om c, Om g, L (second-order part of delta2 delta1):", ok_second)
print("   relation:", rel_sign, " holds at all test momenta:", ok_rel)
print("   all spinor Shiab symbols anticommute with Om (chirality FLIP):", ok_chir)
C = np.vstack(cols)
nz = np.nonzero(C.any(axis=1))[0]
Cs = C[nz]
basis, piv = null_mod(Cs, P1)
print("   P4b: rolled third composition  p^j shiab_S(p^zeta)_j = 0 :  unknowns (c, Om c, g, Om g); constraint rank mod P1 =",
      len(piv), " solution dim =", len(basis))
for v in basis:
    vv = [int(x) if x < P1 // 2 else int(x) - P1 for x in v]
    print("      solution (mod-p lifted):", vv, " exact check:", not (C @ np.array(vv, dtype=np.int64)).any())
print("   exact: p^j ML(p) = 0 at all test momenta:", ok_ML); sys.stdout.flush()

for label, p in (("non-null random", ps_list[0]), ("non-null e0", ps_list[3]), ("null e0+e7", np.array([1] + [0] * 6 + [1] + [0] * 6)),
                 ("null random", None)):
    if p is None:
        # random null integer vector: (a,b,..) with sum eta p^2 = 0 : use p = (3,4,0..;5,0,...)
        p = np.array([3, 4, 0, 0, 0, 0, 0, 5, 0, 0, 0, 0, 0, 0])
    pp = int(sum(eta[a] * int(p[a]) ** 2 for a in range(n)))
    res = {}
    heavy = label in ("non-null random", "null e0+e7")
    for nm, M in ((("L", ML(p)), ("c", Mc(p)), ("g", Mg(p)), ("c+2g", Mc(p) + 2 * Mg(p))) if heavy else (("L", ML(p)),)):
        r1 = rank_mod(M, P1); r2 = rank_mod(M, P2) if nm == "L" else None
        res[nm] = (r1, r2)
        print("      ..", label, nm, res[nm]); sys.stdout.flush()
    print("   P6 symbol ranks [mod P1, mod P2] at %s (p.p=%d): %s ; rank D1 = %d, rank Dv = %d" %
          (label, pp, res, rank_mod(D1(p), P1), rank_mod(Dv(p), P1)))
    sys.stdout.flush()

# ---------------------------------------------------------------- B2 Riemann-type and Weyl-type curvature
def randsym():
    A = rng.integers(-3, 4, size=(n, n)); return A + A.T
def KN(h, k):
    return (np.einsum('ac,bd->abcd', h, k) + np.einsum('bd,ac->abcd', h, k)
            - np.einsum('ad,bc->abcd', h, k) - np.einsum('bc,ad->abcd', h, k))
E = np.diag(eta)
Rm = sum(KN(randsym(), randsym()) for _ in range(3)).astype(object)
assert (Rm + Rm.transpose(1, 0, 2, 3) == 0).all() and (Rm - Rm.transpose(2, 3, 0, 1) == 0).all()
assert (Rm + Rm.transpose(0, 2, 3, 1) + Rm.transpose(0, 3, 1, 2) == 0).all()
Ric = np.einsum('ajak,a->jk', Rm, np.array(eta, dtype=object))    # Ric_jk = eta^{aa} R_ajak
Rs = sum(eta[j] * Ric[j, j] for j in range(n))
# Weyl = R - KN(Schouten, eta); multiply by den = 2 (n-1)(n-2) to stay integral
den = 2 * (n - 1) * (n - 2)
Sch_den = 2 * (n - 1) * Ric - Rs * E.astype(object)                # = den * Schouten
Wd = den * Rm - KN(Sch_den, E.astype(object))
assert not np.einsum('ajak,a->jk', Wd, np.array(eta, dtype=object)).any()
print("B2: random algebraic curvature tensor (3 Kulkarni-Nomizu products), scalar curvature", Rs, "; Weyl part trace-free: OK; Weyl nonzero:", bool(Wd.any()))

def Fof(R):   # 2 F_ab = sum_{c<d} R_abcd gamma^c gamma^d   (F_ab = (1/4) R_abcd gamma^c gamma^d)
    F = np.zeros((n, n, N, N), dtype=np.int64)
    bil = {(c, d): Gu[c] @ Gu[d] for c in range(n) for d in range(c + 1, n)}
    for a in range(n):
        for b in range(a + 1, n):
            acc = np.zeros((N, N), dtype=np.int64)
            for (c, d), B in bil.items():
                r = int(R[a, b, c, d])
                if r: acc += r * B
            F[a, b] = acc; F[b, a] = -acc
    return F

BIL = {(a, b): Gu[a] @ Gu[b] for a in range(n) for b in range(a + 1, n)}
def elem_ops(F):
    out = {}
    SL = sum(BIL[ab] @ F[ab] for ab in BIL)        # gamma^{ab} F_ab
    SR = sum(F[ab] @ BIL[ab] for ab in BIL)
    SLo = sum(Om @ BIL[ab] @ F[ab] for ab in BIL)
    SRo = sum(F[ab] @ Om @ BIL[ab] for ab in BIL)
    for pn, P in (("1", I), ("Om", Om)):
        out["c_left[%s]" % pn] = np.stack([sum(P @ Gu[a] @ F[a, j] for a in range(n)) for j in range(n)])
        out["c_right[%s]" % pn] = np.stack([sum(F[a, j] @ P @ Gu[a] for a in range(n)) for j in range(n)])
        out["LL[%s]" % pn] = np.stack([P @ G[j] @ SL for j in range(n)])
        out["RR[%s]" % pn] = np.stack([SR @ G[j] @ P for j in range(n)])
        for qn, (sl, sr) in (("1", (SL, SR)), ("Om", (SLo, SRo))):
            out["LR[%s;%s]" % (pn, qn)] = np.stack([P @ G[j] @ sr for j in range(n)])
            out["RL[%s;%s]" % (pn, qn)] = np.stack([sl @ P @ G[j] for j in range(n)])
    Lj = out["LL[1]"] + out["c_left[1]"]
    # direct definition as a check for one j
    j = 3
    chk = sum(tri(j, a, b) @ F[a, b] for a in range(n) for b in range(a + 1, n) if j not in (a, b))
    assert (chk == Lj[j]).all()
    out["L"] = Lj
    out["R"] = np.stack([sum(F[a, b] @ tri(j, a, b) for a in range(n) for b in range(a + 1, n) if j not in (a, b)) for j in range(n)])
    out["L'"] = np.stack([Om @ Lj[j] for j in range(n)])
    out["R'"] = np.stack([-(out["R"][j] @ Om) for j in range(n)])     # F Om g_jab = - F g_jab Om  (phase668 / s1 convention)
    return out

F2 = Fof(Rm)        # = 2 F
ops = elem_ops(F2)  # = 2 O(F)
B1_ = np.stack([sum(int(Ric[j, k]) * Gu[k] for k in range(n)) for j in range(n)])
B2_ = np.stack([int(Rs) * G[j] for j in range(n)])
B3_ = np.stack([Om @ B1_[j] for j in range(n)]); B4_ = np.stack([Om @ B2_[j] for j in range(n)])
Bs = [B1_, B2_, B3_, B4_]
def fit(X):
    A = np.stack([b.ravel() for b in Bs], axis=1).astype(object)
    gram = [[int((A[:, i] * A[:, k]).sum()) for k in range(4)] for i in range(4)]
    rhs = [int((A[:, i] * X.ravel().astype(object)).sum()) for i in range(4)]
    import sympy
    sol = sympy.Matrix(gram).LUsolve(sympy.Matrix(rhs))
    sol = [Fr(int(s.p), int(s.q)) for s in sol]
    L_ = np.lcm.reduce([s.denominator for s in sol])
    resid = int(L_) * X.astype(object) - sum(int(s * L_) * b.astype(object) for s, b in zip(sol, Bs))
    return sol, not resid.any()
print("   O(F) on Riemann-type F = x Ric_j^k g_k + y R g_j + x' Om Ric g + y' Om R g   (coefficients for O(F), F=(1/4)R g g):")
for nm in ops:
    sol, exact = fit(ops[nm])
    sol = [s / 2 for s in sol]   # ops were computed for 2F
    print("     %-12s x=%s y=%s x'=%s y'=%s  exact:%s  Einstein-proportional(y=-x/2,y'=-x'/2):%s  zero:%s" %
          (nm, sol[0], sol[1], sol[2], sol[3], exact, sol[1] == -sol[0] / 2 and sol[3] == -sol[2] / 2, not ops[nm].any()))
print("   named members on Riemann-type: E3A=-(L+R) zero? %s ; OmE3A=-(L'+R') zero? %s ; E3C ~ (L-R) zero? %s ; OmE3C ~ (L'-R') zero? %s ; L == R ? %s ; L' == R' ? %s" % (
    not (ops["L"] + ops["R"]).any(), not (ops["L'"] + ops["R'"]).any(), not (ops["L"] - ops["R"]).any(), not (ops["L'"] - ops["R'"]).any(),
    (ops["L"] == ops["R"]).all(), (ops["L'"] == ops["R'"]).all()))
for nm, X in (("E3A", -(ops["L"] + ops["R"])), ("OmE3A", -(ops["L'"] + ops["R'"])), ("(1+Om)E3A", -(ops["L"] + ops["R"] + ops["L'"] + ops["R'"])),
              ("(1-Om)E3A", -(ops["L"] + ops["R"] - ops["L'"] - ops["R'"]))):
    sol, exact = fit(X); sol = [s_ / 2 for s_ in sol]
    print("     %-10s x=%s y=%s x'=%s y'=%s exact:%s" % (nm, sol[0], sol[1], sol[2], sol[3], exact))
FW = Fof(Wd)
opsW = elem_ops(FW)
print("   P7 pure Weyl input: operators that vanish:", sum(1 for k in opsW if not opsW[k].any()), "of", len(opsW),
      "; non-vanishing:", [k for k in opsW if opsW[k].any()])
sys.stdout.flush()

# ---------------------------------------------------------------- B3 general matrix-valued curvature: nilpotency / Leibniz
Fg = np.zeros((n, n, N, N), dtype=np.int64)
for a in range(n):
    for b in range(a + 1, n):
        X = rng.integers(-2, 3, size=(N, N)); Fg[a, b] = X; Fg[b, a] = -X
psi = rng.integers(-3, 4, size=N)
og = elem_ops(Fg)
# vectors (O(F) psi)_j
V = {k: np.concatenate([og[k][j] @ psi for j in range(n)]) for k in ("L", "R", "L'", "R'")}
# shiab_S(F psi): left multiplication on the spinor-valued two-form F psi
chi = {(a, b): Fg[a, b] @ psi for a in range(n) for b in range(a + 1, n)}
SLpsi = np.concatenate([sum(tri(j, a, b) @ chi[(a, b)] for (a, b) in chi if j not in (a, b)) for j in range(n)])
# F ^ shiab_0(psi): F_ab gamma_j^{ab} psi
FS0 = np.concatenate([sum(Fg[a, b] @ (tri(j, a, b) @ psi) for a in range(n) for b in range(a + 1, n) if j not in (a, b)) for j in range(n)])
OmN = np.kron(np.eye(n, dtype=np.int64), Om)
print("B3: general matrix-valued F (random integers), random spinor psi")
print("   shiab_S(F psi) == L(F) psi :", (SLpsi == V["L"]).all(), ";  F^shiab_0(psi) == R(F) psi :", (FS0 == V["R"]).all())
Mat = np.stack([V["L"], V["R"], V["L'"], V["R'"]], axis=1)
print("   rank of {L(F)psi, R(F)psi, L'(F)psi, R'(F)psi} mod P1:", rank_mod(Mat, P1), "(4 = independent)")
print("   => N1+S1 [delta2 delta1 psi = L-part(F) psi  must equal  O(F) psi]: forces x_R = x_R' = 0;")
print("      N3/D2 tied [L-part(F psi) + s F^(L-part)_0 psi = O(F) psi]: forces x_R = s x_L, x_R' = s x_L'.")
# Lie-Leibniz D1 and mixed-bracket variant on matrix-valued zero-form phi
phi = rng.integers(-2, 3, size=(N, N))
Fc = np.zeros_like(Fg)
for a in range(n):
    for b in range(a + 1, n):
        X = Fg[a, b] @ phi - phi @ Fg[a, b]; Fc[a, b] = X; Fc[b, a] = -X
oc = elem_ops(Fc)
names = ["L", "R", "L'", "R'"]
lhs = [np.stack([oc[k][j] - (og[k][j] @ phi - phi @ og[k][j]) for j in range(n)]) for k in names]   # O([F,phi]) - [O(F),phi]
def O0(k, j, a, b):
    T = tri(j, a, b)
    return {"L": T @ phi, "R": phi @ T, "L'": Om @ T @ phi, "R'": phi @ Om @ T}[k]
pairs = [(a, b) for a in range(n) for b in range(a + 1, n)]
rc = []; ra = []
for k in names:
    c_ = []; a_ = []
    for j in range(n):
        accC = np.zeros((N, N), dtype=np.int64); accA = np.zeros((N, N), dtype=np.int64)
        for (a, b) in pairs:
            if j in (a, b): continue
            Z = O0(k, j, a, b)
            accC += Fg[a, b] @ Z - Z @ Fg[a, b]
            accA += Fg[a, b] @ Z + Z @ Fg[a, b]
        c_.append(accC); a_.append(accA)
    rc.append(np.stack(c_)); ra.append(np.stack(a_))
def solve(colsL, colsR, tag, unk):
    A = np.stack([c.ravel() for c in colsL] + [-c.ravel() for c in colsR], axis=1)
    sub = A[::37]            # subsample rows for the modular null space, then verify on all rows exactly
    basis, piv = null_mod(sub, P1)
    print("   %s: unknowns %s ; null space dimension (mod P1, row subsample) = %d" % (tag, unk, len(basis)))
    for v in basis:
        vv = [int(x) if x < P1 // 2 else int(x) - P1 for x in v]
        print("       ", vv, " exact on all rows:", not (A.astype(object) @ np.array(vv, dtype=object)).any())
solve(lhs, rc, "D1 Lie-Leibniz  O([F,phi]) = [O(F),phi] + [F ^ O0(phi)]", "x(L,R,L',R') | y(L,R,L',R') of O0")
solve(lhs, ra, "D1' mixed bracket O([F,phi]) = [O(F),phi] + {F ^ O0(phi)}", "x(L,R,L',R') | y(L,R,L',R') of O0")
sys.stdout.flush()

# ---------------------------------------------------------------- B4 equivariance of the 16 elementary operators (sample generators)
def delta(F, c, d):
    # infinitesimal so(7,7) action generated by 2 S_cd = gamma_c gamma_d (c != d) on a two-form with matrix coefficients
    S2 = G[c] @ G[d]
    out = np.zeros_like(F)
    for a in range(n):
        for b in range(n):
            out[a, b] = S2 @ F[a, b] - F[a, b] @ S2
    # index action rho(t)_k = -2 (t_c eta_dk - t_d eta_ck)
    for b in range(n):
        out[d, b] += -2 * eta[d] * F[c, b]; out[c, b] += 2 * eta[c] * F[d, b]
        out[b, d] += -2 * eta[d] * F[b, c]; out[b, c] += 2 * eta[c] * F[b, d]
    return out
def delta1(T, c, d):
    S2 = G[c] @ G[d]
    out = np.stack([S2 @ T[j] - T[j] @ S2 for j in range(n)])
    out[d] += -2 * eta[d] * T[c]; out[c] += 2 * eta[c] * T[d]
    return out
# sanity: gamma_k is invariant
for (c, d) in ((0, 1), (2, 9), (8, 12)):
    T = np.stack(G)
    assert not delta1(T, c, d).any()
bad = []
for (c, d) in ((0, 1), (2, 9), (8, 12)):
    oD = elem_ops(delta(Fg, c, d))
    for k in og:
        if not (oD[k] == delta1(og[k], c, d)).all(): bad.append((k, c, d))
print("B4: so(7,7)-equivariance of all %d listed operators on 3 generators (compact, mixed, non-compact planes): failures = %s" % (len(og), bad))
print("done")

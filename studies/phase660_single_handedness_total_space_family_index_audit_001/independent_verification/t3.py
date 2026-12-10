from lib import *
rng = np.random.default_rng(7)
SP = IDXM  # Omega=-1 half = (L;16)+(R;16b) : the study's S+
SM = IDXP
sub = np.ix_(SP, SP)
T = G[6]  # time direction of the base
A = (C @ T)[sub]          # real antisymmetric
Jr = J[sub]
S = A @ Jr                # real symmetric (C Gamma_t J)
print("A=C Gamma_t on S+: antisym", np.array_equal(A.T, -A), "; A J sym:", np.array_equal(S.T, S), "; [A,J]=0:", np.array_equal(A @ Jr, Jr @ A))
print("A^2 =", (A @ A)[0, 0], "* 1:", np.array_equal(A @ A, (A @ A)[0, 0] * np.eye(64, dtype=np.int64)))


def inertia(H, tol=1e-8):
    w = np.linalg.eigvalsh(H)
    return int((w > tol).sum()), int((w < -tol).sum()), int((abs(w) <= tol).sum())


print("\n-- sesquilinear/bilinear invariants --")
print("invariant sesquilinear forms on C^128 = complex span of invariant real bilinears {C, C Omega} (gens real): both S+ x S- only (t12).")
print("=> no invariant psi^dag X psi on one handedness; kinetic psi^dag C Gamma^a d_a psi exists on S+ (C Gamma_a block-diagonal):",
      not (C @ T)[np.ix_(SP, SM)].any(), bool(A.any()))

# (i) all stabiliser-of-time invariant sesquilinear forms on complex S+ : so(3) + spin(6,4)
SO3 = [11, 12, 13]
gens = [g[sub] for g in chain(SO3) + chain(FIB)]
diags = [np.diag((P[k] @ N[k])[sub]) for k in range(4)]
m, nul, nulf, basis = inv_space(gens, diags, 64, 'form')
print("\nS+ (64): forms invariant under so(3)+spin(6,4): unknowns %d nullity<=%d float %d ; A and A J are solutions: %s"
      % (m, nul, nulf, all(np.array_equal(g.T @ X + X @ g, 0 * X) for g in gens for X in (A, S))))
# Spin(6,4) alone
gens_i = [g[sub] for g in chain(FIB)]
m, nul, nulf, basis_i = inv_space(gens_i, diags, 64, 'form')
print("S+ (64): forms invariant under spin(6,4) ALONE (no Lorentz requirement at all): nullity<=%d float %d" % (nul, nulf))
worst = 0
cnt = Counter()
for t in range(400):
    c = rng.normal(size=len(basis_i)) + 1j * rng.normal(size=len(basis_i))
    Y = sum(ci * X for ci, X in zip(c, basis_i))
    Hm = (Y + Y.conj().T) / 2
    cnt[inertia(Hm)] += 1
print("   inertia of 400 random Hermitian members of that space:", dict(cnt))

# general Hermitian invariant time form on complex S+: H = i*alpha*A + beta*A J
print("\nHermitian invariant time forms on complex S+: H(alpha,beta) = i alpha A + beta A J")
for al, be in ((1, 0), (0, 1), (1, 1), (1, -1), (1, 2), (2, 1), (1, -3), (-3, 1)):
    Hm = 1j * al * A + be * S
    assert np.allclose(Hm, Hm.conj().T)
    print("   alpha=%2d beta=%2d inertia (+,-,0) = %s" % (al, be, inertia(Hm)))
# exact: (iA)^2 = -A^2 = 1 and trace 0
H1 = 1j * A
print("exact: (iA)^2 = 1:", np.allclose(H1 @ H1, np.eye(64)), " tr(iA) =", np.trace(H1), " => inertia (32,32)")
print("exact: (AJ)^2 = 1:", np.array_equal(S @ S, np.eye(64, dtype=np.int64)), " tr(AJ) =", np.trace(S), " => inertia (32,32)")
# restriction to the two complex irreducible pieces V+- = {J = +-i}
Pp = (np.eye(64) - 1j * Jr) / 2
Pm = (np.eye(64) + 1j * Jr) / 2
for nm, Hm in (("iA  (Spin(7,7)-covariant)", H1), ("AJ  (split only)", S.astype(complex))):
    tp = np.trace(Pp @ Hm).real
    tm = np.trace(Pm @ Hm).real
    print(" %s: on J=+i piece (32-dim): tr=%g -> inertia (%d,%d);  on J=-i piece: tr=%g -> inertia (%d,%d)"
          % (nm, tp, (32 + tp) / 2, (32 - tp) / 2, tm, (32 + tm) / 2, (32 - tm) / 2))
# which piece is (L;16)? chi4 = c*V4 ; identify by Lorentz weight: H5 H6 = +1  <->  L
chiL = (Hc[5] @ Hc[6])[sub]
print(" J=+i piece has H5H6 =", np.unique(np.round(np.linalg.eigvals(Pp @ chiL @ Pp).real, 6)), "(nonzero value: +1 means it is the L piece)")
# family comparison: express the J=-i piece through the conjugate field
w, v = np.linalg.eigh(Pp)
Vp = v[:, w > 0.5]                     # orthonormal basis of J=+i piece
for nm, Hm in (("iA", H1), ("AJ", S.astype(complex))):
    h1 = Vp.conj().T @ Hm @ Vp
    h2 = Vp.T @ Hm @ Vp.conj()         # on conj basis (J=-i piece)
    form_on_conj_field = h2.conj()     # i chi^dag h2 d chi == i xi^dag conj(h2) d xi  (anticommuting, up to total derivative), xi=conj(chi)
    print(" %s: second family rewritten as a field of the same type as the first: form = %+d * (first family form); inertia of first family form: %s"
          % (nm, 1 if np.allclose(form_on_conj_field, h1) else (-1 if np.allclose(form_on_conj_field, -h1) else 0), inertia(h1)))
# the form on the 16 itself: H|V+ = 1_2 (x) h16. so(3)-invariance => check by Casimir multiplicity: eigenvalues degenerate in pairs
h1 = Vp.conj().T @ H1 @ Vp
print(" => invariant Hermitian form on (L;16) = 1_2 (x) h_16, h_16 of signature (%d,%d)" % (inertia(h1)[0] // 2, inertia(h1)[1] // 2))

# real single S+ with split symmetry: K = A J real symmetric
print("\nreal S+ (64 real anticommuting comps), split symmetry only: K = C Gamma_t J : inertia", inertia(S.astype(float)))
# complex S+ as 128 real components with the covariant term: K = [[0,A],[-A,0]]
K = np.block([[0 * A, A], [-A, 0 * A]]).astype(float)
print("complex S+ covariant term as real symmetric form on 128 real comps: sym", np.allclose(K, K.T), " inertia", inertia(K))

# ---------- full-spinor control ----------
print("\n-- control: full spinor (complex 128) --")
AT = C @ T
AO = C @ OMEGA @ T
print("C Gamma_t antisym:", np.array_equal(AT.T, -AT), " C Omega Gamma_t antisym:", np.array_equal(AO.T, -AO),
      " => a REAL full 128 anticommuting spinor has no Spin(7,7)-covariant first-order term either")
for a, b in ((1, 0), (0, 1), (1, 1), (1, -1), (2, 1), (1, 3)):
    Hm = 1j * (a * AT + b * AO)
    print("   H = i(%d C G_t + %d C Omega G_t): inertia %s" % (a, b, inertia(Hm)))
gens = chain(SO3) + chain(FIB)
diags = [np.diag(P[k] @ N[k]) for k in range(4)]
m, nul, nulf, basis = inv_space(gens, diags, 128, 'form')
print("full 128: forms invariant under so(3)+spin(6,4): unknowns %d nullity<=%d float %d" % (m, nul, nulf))
cnt = Counter()
for t in range(300):
    c = rng.normal(size=len(basis)) + 1j * rng.normal(size=len(basis))
    Y = sum(ci * X for ci, X in zip(c, basis))
    Hm = (Y + Y.conj().T) / 2
    cnt[inertia(Hm)] += 1
print("   inertia of 300 random Hermitian members:", dict(cnt))
gens_i = chain(FIB)
m, nul, nulf, basis_i = inv_space(gens_i, diags, 128, 'form')
print("full 128: forms invariant under spin(6,4) alone: nullity<=%d float %d" % (nul, nulf))
cnt = Counter()
for t in range(300):
    c = rng.normal(size=len(basis_i)) + 1j * rng.normal(size=len(basis_i))
    Y = sum(ci * X for ci, X in zip(c, basis_i))
    Hm = (Y + Y.conj().T) / 2
    cnt[inertia(Hm)] += 1
print("   inertia of 300 random Hermitian members:", dict(cnt))
# compact subgroup comparison: maximal compact spin(6)+spin(4) does admit positive forms
gens_c = [g[sub] for g in chain([0, 1, 2, 3, 4, 5]) + chain([7, 8, 9, 10]) + chain(SO3)]
print("control: identity form on S+ invariant under so(3)+spin(6)+spin(4):", all(np.array_equal(g.T + g, 0 * g) for g in gens_c),
      " ; under a fibre boost P0N0:", np.array_equal((P[0] @ N[0])[sub].T + (P[0] @ N[0])[sub], 0 * A))

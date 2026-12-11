# x670 part E: conditional consequences at the algebraic / [zeroth-order-operator; WORDS REPLACED IN THE REPOSITORY COPY] level. Exact arithmetic.
# Unitary gauge (nu = 0): quadratic operator on the odd one-form tau = zeta,
#   Ktilde_JB(u) = G_JAB u^A + a G_JB + b g_JB     (units: overall factor -nE/N removed; d_A -> u_A, C5)
# with a = -(4/3)(n-2) x0 from the cubic term at T0 = x0 G, and b = -kappa/nE from the kappa term.
import sys
from fractions import Fraction as Fr
import numpy as np
import sympy as sp
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from cl import gammas, lcg, mono, find_C

OUT = []


def P(*a):
    s = " ".join(str(x) for x in a)
    print(s)
    OUT.append(s)
    sys.stdout.flush()


def g3_of(G, j, a, b):
    if j == a or j == b or a == b:
        return None
    return G[j] @ G[a] @ G[b]


def contraction_identity(m):
    """sum_A g^AA {G_A, G_JAB} = -2(n-2) G_J G_B (J != B);  sum_A g^AA G_JAB G_A = -(n-2) G_J G_B."""
    G, sig = gammas(m)
    n = 2 * m
    ok1 = ok2 = True
    for J in range(n):
        for B in range(n):
            if J == B:
                continue
            acc = np.zeros_like(G[0])
            acc2 = np.zeros_like(G[0])
            for A in range(n):
                g = g3_of(G, J, A, B)
                if g is None:
                    continue
                acc += sig[A] * (G[A] @ g + g @ G[A])
                acc2 += sig[A] * (g @ G[A])
            if not np.array_equal(acc, -2 * (n - 2) * (G[J] @ G[B])):
                ok1 = False
            if not np.array_equal(acc2, -(n - 2) * (G[J] @ G[B])):
                ok2 = False
    P("  n=%d: sum_A {G^A, G_JAB} == -2(n-2) G_JB : %s ; sum_A G_JAB G^A == -(n-2) G_JB : %s" % (n, ok1, ok2))
    P("        => cubic term (2/3){T^A,G_JAB} at T = x0 G gives a = -(4/3)(n-2) x0 = %s x0 ; minimal coupling G_JAB T^A would give -(n-2) x0 = %d x0"
      % (str(Fr(-4 * (n - 2), 3)), -(n - 2)))


def build_K(G, sig, u2, a2, b2):
    """integer matrix 2*Ktilde: entries (J,al),(B,be), LOWER J,B:  G_JAB (2u^A) + 2a G_J G_B (J!=B) + 2b g_JB.
    u2 = 2*u_A (lower, integers), a2 = 2a, b2 = 2b integers."""
    n = len(G)
    N = G[0].shape[0]
    K = np.zeros((n * N, n * N), dtype=np.int64)
    I = np.eye(N, dtype=np.int64)
    for J in range(n):
        for B in range(n):
            blk = np.zeros((N, N), dtype=np.int64)
            if J == B:
                blk += b2 * sig[J] * I
            else:
                blk += a2 * (G[J] @ G[B])
                for A in range(n):
                    if A in (J, B) or u2[A] == 0:
                        continue
                    blk += (sig[A] * u2[A]) * (G[J] @ G[A] @ G[B])
            K[J * N:(J + 1) * N, B * N:(B + 1) * N] = blk
    return K


def null_basis(m):
    """vector-index change of basis: planes k = 1..m-1 -> e_pos +- e_neg; plane 0 untouched."""
    n = 2 * m
    V = np.zeros((n, n), dtype=np.int64)
    V[0, 0] = 1
    V[m, m] = 1
    for k in range(1, m):
        V[k, k] = 1
        V[m + k, k] = 1
        V[k, m + k] = 1
        V[m + k, m + k] = -1
    return V


def exact_rank_blocks(K):
    """exact rank over Q through connected components of the bipartite non-zero pattern."""
    R, C = K.shape
    rows, cols = np.nonzero(K)
    A = coo_matrix((np.ones(len(rows), dtype=np.int8), (rows, cols + R)), shape=(R + C, R + C))
    ncomp, lab = connected_components(A, directed=False)
    rank = 0
    sizes = {}
    from collections import defaultdict
    rmap, cmap = defaultdict(list), defaultdict(list)
    for i in range(R):
        rmap[lab[i]].append(i)
    for j in range(C):
        cmap[lab[R + j]].append(j)
    for c in set(lab):
        ri, ci = rmap.get(c, []), cmap.get(c, [])
        if not ri or not ci:
            continue
        sub = K[np.ix_(ri, ci)]
        rk = sp.Matrix(sub.tolist()).rank() if max(len(ri), len(ci)) <= 40 else None
        if rk is None:
            rk = rank_fraction(sub)
        rank += rk
        key = (len(ri), len(ci))
        sizes[key] = sizes.get(key, 0) + 1
    return rank, sizes


def rank_fraction(M):
    M = [[Fr(int(x)) for x in row] for row in M]
    r = 0
    rows, cols = len(M), len(M[0])
    for c in range(cols):
        piv = next((i for i in range(r, rows) if M[i][c] != 0), None)
        if piv is None:
            continue
        M[r], M[piv] = M[piv], M[r]
        pv = M[r][c]
        for i in range(r + 1, rows):
            if M[i][c] != 0:
                f = M[i][c] / pv
                M[i] = [x - f * y for x, y in zip(M[i], M[r])]
        r += 1
        if r == rows:
            break
    return r


def rank_mod(A, p):
    A = np.array(A, dtype=np.int64) % p
    rows, cols = A.shape
    r = 0
    for c in range(cols):
        if r >= rows:
            break
        nzr = np.nonzero(A[r:, c])[0]
        if len(nzr) == 0:
            continue
        piv = r + nzr[0]
        if piv != r:
            A[[r, piv]] = A[[piv, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        idx = np.nonzero(A[:, c])[0]
        idx = idx[idx != r]
        if len(idx):
            A[idx] = (A[idx] - np.outer(A[idx, c], A[r])) % p
        r += 1
    return r


def u_with_square(m, s2, plane=0):
    """2*u (integers) with u in plane 0 (directions pos0 = index 0, neg0 = index m): u.u = s,
    u = ((s+1)/2) e_pos + ((s-1)/2) e_neg ; pass s as an integer; returns list of 2u_A (lower index = same numbers
    up to the sign of the metric: u_A lower; u^A = g^AA u_A; u.u = u_pos^2 - u_neg^2)."""
    n = 2 * m
    u2 = [0] * n
    u2[0] = s2 + 1
    u2[m] = s2 - 1
    return u2


def shells(m, a, b, extra_s=(), tag=""):
    """a, b integers. scan u.u = s over predicted shells and controls."""
    G, sig = gammas(m)
    n, N = 2 * m, 2 ** m
    V = null_basis(m)
    VV = np.kron(V, np.eye(N, dtype=np.int64))
    pred32 = (b - a) ** 2
    mu = Fr((b - a) * ((n - 1) * a + b), (n - 2) * b) if b != 0 else None
    P("  [n=%d] %s a = %s, b = %s : predicted shells u.u = (b-a)^2 = %s (spin-3/2 type) and u.u = mu^2, mu = (b-a)((n-1)a+b)/((n-2)b) = %s"
      % (n, tag, a, b, pred32, mu))
    cases = [("u = 0", None)]
    cases.append(("null u (u.u = 0, u != 0)", 0))
    cases.append(("generic u.u = 5", 5))
    cases.append(("generic u.u = -7", -7))
    cases.append(("shell u.u = (b-a)^2", pred32))
    if mu is not None and mu.denominator == 1:
        cases.append(("shell u.u = mu^2", int(mu) ** 2))
    for s in extra_s:
        cases.append(("extra u.u = %s" % s, s))
    results = {}
    for label, s in cases:
        if s is None:
            u2 = [0] * n
        else:
            u2 = u_with_square(m, s)
            # check: (u.u) = ((s+1)^2 - (s-1)^2)/4 = s
            assert (u2[0] ** 2 - u2[m] ** 2) == 4 * s
        K = build_K(G, sig, u2, 2 * a, 2 * b)
        Kp = VV.T @ K @ VV
        rk, sizes = exact_rank_blocks(Kp)
        results[label] = n * N - rk
        P("     %-28s rank %d of %d, kernel dimension %d   [exact over Q; block sizes %s]"
          % (label, rk, n * N, n * N - rk, dict(sorted(sizes.items()))))
        if n * N <= 400 or label.startswith("shell u.u = mu") or label.startswith("null"):
            if n * N <= 2000:
                r1 = rank_mod(K, 2147483629)
                P("        cross-check without the basis change: rank mod 2147483629 = %d" % r1)
    P("     predicted kernel dimensions: (n-2)N/2 = %d on the first shell, N/2 = %d on the second" % ((n - 2) * N // 2, N // 2))
    return results


def det_polynomials(m, a, b):
    """exact determinant of each block as a polynomial in s = u.u along u(s); n = 4, 6 (and 14 block types)."""
    G, sig = gammas(m)
    n, N = 2 * m, 2 ** m
    V = null_basis(m)
    VV = np.kron(V, np.eye(N, dtype=np.int64))
    s = sp.symbols('s')
    # K(u(s)) = K0 + s K1 with 2u = (s+1, ..., s-1): build at s=0 and s=1
    K0 = VV.T @ build_K(G, sig, u_with_square(m, 0), 2 * a, 2 * b) @ VV
    K1 = VV.T @ build_K(G, sig, u_with_square(m, 1), 2 * a, 2 * b) @ VV - K0
    pat = (K0 != 0) | (K1 != 0)
    R = n * N
    rows, cols = np.nonzero(pat)
    A = coo_matrix((np.ones(len(rows), dtype=np.int8), (rows, cols + R)), shape=(2 * R, 2 * R))
    ncomp, lab = connected_components(A, directed=False)
    from collections import defaultdict
    rmap, cmap = defaultdict(list), defaultdict(list)
    for i in range(R):
        rmap[lab[i]].append(i)
    for j in range(R):
        cmap[lab[R + j]].append(j)
    facs = {}
    total_deg = 0
    for c in set(lab):
        ri, ci = rmap.get(c, []), cmap.get(c, [])
        if len(ri) != len(ci) or not ri:
            P("     non-square block", len(ri), len(ci))
            continue
        M = sp.Matrix(K0[np.ix_(ri, ci)].tolist()) + s * sp.Matrix(K1[np.ix_(ri, ci)].tolist())
        d = sp.factor(M.det(method='berkowitz'))
        key = (len(ri), sp.factor_list(d)[1].__repr__())
        facs[key] = facs.get(key, 0) + 1
        total_deg += sp.degree(d, s) if d != 0 else 0
    P("  [n=%d] a=%s b=%s: determinant of every block as a polynomial in s = u.u (exact, sympy):" % (n, a, b))
    for (size, f), cnt in sorted(facs.items(), key=lambda kv: (kv[0][0], kv[0][1])):
        P("       %4d block(s) of size %2d: factors %s" % (cnt, size, f))
    P("       total degree in s: %d  (= (n-1)N/2 = %d expected if only the two shells occur)" % (total_deg, (n - 1) * N // 2))


def lorentzian_health(a, b, tag):
    """Cl(3,1), g = diag(-,+,+,+), real Majorana gammas; h = i G_0 (G_a in u(h)).
    Lagrangian  L = - psibar_J [ G^{JAB} d_A + a G^{JB} + b g^{JB} ] psi_B  (the sign pattern of the standard
    mostly-plus Dirac Lagrangian -psibar(G.d + m)psi), rest frame d_0 -> -iE.
    Q(E) = -h K(E) (Hermitian); modes = kernel of Q(E); norm = v^dagger (dQ/dE) v."""
    I2 = sp.eye(2)
    s1 = sp.Matrix([[0, 1], [1, 0]])
    s3 = sp.Matrix([[1, 0], [0, -1]])
    e2 = sp.Matrix([[0, 1], [-1, 0]])
    kr = sp.kronecker_product
    G0 = kr(e2, s1)
    G1 = kr(s1, I2)
    G2 = kr(s3, I2)
    G3 = kr(e2, e2)
    Gl = [G0, G1, G2, G3]
    g = [-1, 1, 1, 1]
    for x in range(4):
        for y in range(4):
            ac = Gl[x] * Gl[y] + Gl[y] * Gl[x]
            assert ac == (2 * g[x] * sp.eye(4) if x == y else sp.zeros(4))
    Gu = [g[x] * Gl[x] for x in range(4)]
    h = sp.I * G0
    assert h.H == h and all(h * Gl[x] == -Gl[x].H * h for x in range(4))
    E = sp.symbols('E', real=True)

    def g3u(J, A, B):
        if len({J, A, B}) < 3:
            return sp.zeros(4)
        return Gu[J] * Gu[A] * Gu[B]
    Kb = [[None] * 4 for _ in range(4)]
    for J in range(4):
        for B in range(4):
            blk = g3u(J, 0, B) * (-sp.I * E)
            if J != B:
                blk += a * Gu[J] * Gu[B]
            else:
                blk += b * g[J] * sp.eye(4)
            Kb[J][B] = -h * blk
    Q = sp.Matrix(sp.BlockMatrix(Kb))
    herm = sp.simplify(Q - Q.H) == sp.zeros(16)
    det = sp.factor(Q.det(method='berkowitz'))
    dQ = Q.diff(E)
    P("  [Cl(3,1)] %s a = %s, b = %s : Q(E) Hermitian: %s ; det Q(E) = %s" % (tag, a, b, herm, det))
    roots = sp.roots(sp.Poly(det, E)) if det != 0 else {}
    summary = []
    for r, mult in sorted(roots.items(), key=lambda kv: sp.N(kv[0])):
        if not r.is_rational:
            summary.append((r, mult, "irrational root - not analysed"))
            continue
        Qr = Q.subs(E, r)
        ns = Qr.nullspace()
        Vm = sp.Matrix.hstack(*ns) if ns else None
        if Vm is None:
            continue
        Gram = sp.simplify(Vm.H * dQ.subs(E, r) * Vm)
        ev = Gram.eigenvals()
        pos = sum(mu for val, mu in ev.items() if val > 0)
        neg = sum(mu for val, mu in ev.items() if val < 0)
        zer = sum(mu for val, mu in ev.items() if val == 0)
        summary.append((r, mult, "kernel dim %d, Gram inertia (+%d, -%d, 0:%d)" % (len(ns), pos, neg, zer)))
    for r, mult, txt in summary:
        P("       root E = %s (algebraic multiplicity %d): %s" % (r, mult, txt))
    return summary


def chirality_pairing(m):
    G, sig = gammas(m)
    n, N = 2 * m, 2 ** m
    Cm, _ = find_C(G, -1)
    Om = mono(G, range(n))
    assert np.array_equal(Om @ Om, np.eye(N, dtype=np.int64))
    Pp = (np.eye(N, dtype=np.int64) + Om)
    Pm = (np.eye(N, dtype=np.int64) - Om)
    even = G[0] @ G[1]
    odd = G[0] @ G[1] @ G[2]
    z = lambda M: not M.any()
    P("  n=%d, h = C_-: same-chirality pairing through an EVEN Clifford element vanishes (P+^T h X P+ = 0): %s ; "
      "opposite-chirality pairing through an ODD element vanishes (P+^T h X P- = 0): %s"
      % (n, z(Pp.T @ Cm @ even @ Pp) and z(Pm.T @ Cm @ even @ Pm) and z(Pp.T @ Cm @ Pp),
         z(Pp.T @ Cm @ odd @ Pm) and z(Pm.T @ Cm @ odd @ Pp)))
    P("        => kinetic term (G_JAB, odd) pairs equal 14D chiralities, both mass terms (G_JB, g_JB: even) pair "
      "OPPOSITE chiralities (Dirac type / vector-like): %s" % (not z(Pp.T @ Cm @ even @ Pm) and not z(Pp.T @ Cm @ odd @ Pp)))


def main():
    P("x670 part E - conditional consequences (algebraic level); exact arithmetic")
    P("")
    P("E0. contraction identities")
    for m in (2, 3, 7):
        contraction_identity(m)
    P("")
    P("E1. chirality structure of the bilinears (h = C_-)")
    for m in (3, 7):
        chirality_pairing(m)
    P("")
    P("E2. shells and kernel dimensions in unitary gauge, Ktilde = G_JAB u^A + a G_JB + b g_JB")
    P("    on-shell flat background T0 = x0 G: a = -(4/3)(n-2) x0, b = -kappa/nE = 2(n-1)(n-2) x0")
    # n = 4: x0 = 9 -> a = -24, b = 108 ; mu = (2/9)(3n-1) x0 = 22
    shells(2, -24, 108, tag="T0 background, x0 = 9:")
    det_polynomials(2, -24, 108)
    # n = 6: x0 = 9 -> a = -48, b = 360 ; mu = 34
    shells(3, -48, 360, tag="T0 background, x0 = 9:")
    det_polynomials(3, -48, 360)
    # n = 14: x0 = 9 -> a = -144, b = 2808 ; b - a = 2952 ; mu = 82
    shells(7, -144, 2808, tag="T0 background, x0 = 9:")
    P("    trivial background T = 0: a = 0, b = -kappa/nE (take b = n-2 so that mu = b/(n-2) = 1)")
    shells(2, 0, 2, tag="trivial background:")
    det_polynomials(2, 0, 2)
    shells(3, 0, 4, tag="trivial background:")
    det_polynomials(3, 0, 4)
    shells(7, 0, 12, tag="trivial background:")
    P("    kappa = 0, trivial background: a = b = 0 (pure gauge-type operator)")
    shells(3, 0, 0, tag="kappa = 0:")
    shells(7, 0, 0, tag="kappa = 0:")
    P("    control: tuned mass term (b = 0, a != 0)")
    shells(3, 5, 0, tag="tuned control:")
    P("")
    P("E3. Lorentzian analogue Cl(3,1): sign of the norm on each shell (rest frame)")
    lorentzian_health(sp.Integer(3), sp.Integer(0), "tuned control (G^{JB} mass only):")
    lorentzian_health(sp.Integer(0), sp.Integer(2), "trivial background of the extension (metric-type mass only):")
    # n = 4 flat on-shell values: a = -(8/3) x0, b = 12 x0 ; x0 = 9: a = -24, b = 108
    lorentzian_health(sp.Integer(-24), sp.Integer(108), "T0 background of the extension, n = 4, x0 = 9:")
    lorentzian_health(sp.Integer(-24), sp.Integer(0), "same a, kappa term dropped:")
    with open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_E_consequences.txt", "w") as f:
        f.write("\n".join(OUT) + "\n")


if __name__ == "__main__":
    main()

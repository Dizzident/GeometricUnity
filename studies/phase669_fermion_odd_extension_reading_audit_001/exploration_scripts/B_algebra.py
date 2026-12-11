# x670 part B(1): candidate Lie superalgebras. Exact integer / rational arithmetic.
import itertools
import sys
from fractions import Fraction as Fr
import numpy as np
from cl import gammas, check_clifford, mono, find_C, lcg

OUT = []


def P(*a):
    s = " ".join(str(x) for x in a)
    print(s)
    OUT.append(s)
    sys.stdout.flush()


# ---------------------------------------------------------------- signed permutations
class SP:
    """signed permutation matrix M[i, p[i]] = s[i]"""
    __slots__ = ("p", "s")

    def __init__(self, p, s):
        self.p = p
        self.s = s

    @staticmethod
    def from_dense(M):
        p = np.argmax(np.abs(M), axis=1)
        s = M[np.arange(M.shape[0]), p]
        assert np.all(np.abs(s) == 1) and np.count_nonzero(M) == M.shape[0]
        return SP(p.astype(np.int64), s.astype(np.int64))

    def __matmul__(self, o):
        return SP(o.p[self.p], self.s * o.s[self.p])

    def T(self):
        N = len(self.p)
        p2 = np.empty(N, dtype=np.int64)
        s2 = np.empty(N, dtype=np.int64)
        p2[self.p] = np.arange(N)
        s2[self.p] = self.s
        return SP(p2, s2)

    def eq(self, o, sign=1):
        return np.array_equal(self.p, o.p) and np.array_equal(self.s, sign * o.s)

    def dense(self):
        N = len(self.p)
        M = np.zeros((N, N), dtype=np.int64)
        M[np.arange(N), self.p] = self.s
        return M

    def square_sign(self):
        q = self @ self
        N = len(self.p)
        assert np.array_equal(q.p, np.arange(N)) and (np.all(q.s == 1) or np.all(q.s == -1))
        return int(q.s[0])


def structure(m):
    P("")
    P("=" * 78)
    P("Cl(%d,%d): n = %d, N = %d" % (m, m, 2 * m, 2 ** m))
    G, sig = gammas(m)
    n = 2 * m
    N = 2 ** m
    P("Clifford relations {G_a,G_b} = 2 g_ab, g = diag(+^m, -^m):", check_clifford(G, sig))
    Cm, subm = find_C(G, -1)
    Cp, subp = find_C(G, +1)
    P("C_- (C G_a = -G_a^T C): product of generators", subm, " symmetric:", np.array_equal(Cm, Cm.T),
      " antisymmetric:", np.array_equal(Cm, -Cm.T))
    P("C_+ (C G_a = +G_a^T C): product of generators", subp, " symmetric:", np.array_equal(Cp, Cp.T),
      " antisymmetric:", np.array_equal(Cp, -Cp.T))
    if np.array_equal(Cm, Cm.T):
        sq = Cm @ Cm
        assert np.array_equal(sq, np.eye(N, dtype=np.int64)) or np.array_equal(sq, -np.eye(N, dtype=np.int64))
        tr = int(np.trace(Cm))
        P("  C_- real symmetric, C_-^2 = %+d, trace %d -> inertia (%d,%d) [exact: eigenvalues +-1]"
          % (int(sq[0, 0]), tr, (N + tr) // 2, (N - tr) // 2))
    # chirality blocks of C_-
    Om = mono(G, range(n))
    P("  volume element squared: %+d ; C_- anticommutes with volume (pairs S+ with S-):"
      % int((Om @ Om)[0, 0]), np.array_equal(Cm @ Om, -Om @ Cm), "; commutes:", np.array_equal(Cm @ Om, Om @ Cm))
    # degree patterns
    Gs = [SP.from_dense(g) for g in G]
    Cms, Cps = SP.from_dense(Cm), SP.from_dense(Cp)
    ident = SP(np.arange(N, dtype=np.int64), np.ones(N, dtype=np.int64))
    pat_m, pat_p = {}, {}
    comp = {}
    exhaustive = True
    for k in range(n + 1):
        sm, sp_ = set(), set()
        for I in itertools.combinations(range(n), k):
            e = ident
            for a in I:
                e = e @ Gs[a]
            # e in so(C_-) iff e^T C + C e = 0
            lhs = e.T() @ Cms
            rhs = Cms @ e
            if lhs.eq(rhs, -1):
                sm.add("anti")
            elif lhs.eq(rhs, +1):
                sm.add("self")
            else:
                sm.add("neither")
            lhs = e.T() @ Cps
            rhs = Cps @ e
            if lhs.eq(rhs, -1):
                sp_.add("anti")
            elif lhs.eq(rhs, +1):
                sp_.add("self")
            else:
                sp_.add("neither")
            r = sum(1 for a in I if sig[a] < 0)
            comp.setdefault(k, {}).setdefault(e.square_sign(), 0)
            comp[k][e.square_sign()] += 1
        pat_m[k] = sm
        pat_p[k] = sp_
    P("  [computed, all %d monomials] degree -> adjointness w.r.t. C_- :" % (2 ** n),
      {k: "/".join(sorted(v)) for k, v in pat_m.items()})
    P("  [computed, all %d monomials] degree -> adjointness w.r.t. C_+ :" % (2 ** n),
      {k: "/".join(sorted(v)) for k, v in pat_p.items()})
    from math import comb
    d_so = sum(comb(n, k) for k in range(n + 1) if pat_m[k] == {"anti"})
    d_sp = sum(comb(n, k) for k in range(n + 1) if pat_p[k] == {"anti"})
    P("  dim{X real: X^T C_- + C_- X = 0} =", d_so, " (N(N-1)/2 = %d, N(N+1)/2 = %d)" % (N * (N - 1) // 2, N * (N + 1) // 2))
    P("  dim{X real: X^T C_+ + C_+ X = 0} =", d_sp)
    P("  degrees anti w.r.t. C_- :", [k for k in range(n + 1) if pat_m[k] == {"anti"}])
    P("  degrees anti w.r.t. C_+ :", [k for k in range(n + 1) if pat_p[k] == {"anti"}])
    # u(h) with h = C_-: real e_I in u iff anti; i e_I in u iff self. Draft (3.27) pattern:
    ok327 = all((pat_m[k] == {"anti"}) == (k % 4 in (1, 2)) for k in range(n + 1))
    P("  u(C_-) = Lambda^{1,2 mod 4} + i Lambda^{0,3 mod 4} (the pattern of draft eq 3.27):", ok327,
      "; real dimension", sum(comb(n, k) for k in range(n + 1)), "= N^2 =", N * N)
    # compact directions: X^2 = -1
    # real form u(C_-) /\ sp(C_+ , C): e_I (anti/anti) and i e_I (self w.r.t. C_-, anti w.r.t. C_+)
    kc = 0
    tot = 0
    for k in range(n + 1):
        for sq, cnt in comp[k].items():
            if pat_m[k] == {"anti"} and pat_p[k] == {"anti"}:
                tot += cnt
                if sq == -1:
                    kc += cnt
            if pat_m[k] == {"self"} and pat_p[k] == {"anti"}:
                tot += cnt
                if sq == +1:      # (i e)^2 = -e^2
                    kc += cnt
    P("  u(C_-) /\\ sp(C_+,C): real dim %d, compact directions (X^2 = -1): %d ; u(N/2) has %d, sp(N/4)+sp(N/4) has %d"
      % (tot, kc, (N // 2) ** 2, 2 * (N // 4) * (2 * (N // 4) + 1)))
    # compact count of u(C_-) itself
    kc_u = 0
    for k in range(n + 1):
        for sq, cnt in comp[k].items():
            if pat_m[k] == {"anti"} and sq == -1:
                kc_u += cnt
            if pat_m[k] == {"self"} and sq == +1:
                kc_u += cnt
    P("  u(C_-): compact directions %d (u(p)+u(q) with p=q=N/2 has %d) -> real form u(%d,%d)"
      % (kc_u, 2 * (N // 2) ** 2, N // 2, N // 2))
    # so(C_-) /\ sp(C_+) degrees
    both = [k for k in range(n + 1) if pat_m[k] == {"anti"} and pat_p[k] == {"anti"}]
    P("  so(C_-) /\\ sp(C_+): degrees", both, " dim", sum(comb(n, k) for k in both), " ((N/2)^2 = %d)" % ((N // 2) ** 2))
    return G, sig, Cm, Cp


# ---------------------------------------------------------------- gl(N|1) as supermatrices (numeric coordinates)
def sbr(X, Y):
    """super bracket of homogeneous elements X=(parity, M) with M an (N+1)x(N+1) integer matrix"""
    px, MX = X
    py, MY = Y
    s = -1 if (px and py) else 1
    return ((px + py) % 2, MX @ MY - s * (MY @ MX))


def jacobi_violations(elems_even, elems_odd, zero_like):
    bad = 0
    tested = 0
    pool = [(0, e) for e in elems_even] + [(1, o) for o in elems_odd]
    for X, Y, Z in itertools.product(pool, repeat=3):
        lhs = sbr(X, sbr(Y, Z))[1]
        s = -1 if (X[0] and Y[0]) else 1
        rhs = sbr(sbr(X, Y), Z)[1] + s * sbr(Y, sbr(X, Z))[1]
        tested += 1
        if not np.array_equal(lhs, rhs):
            bad += 1
    return tested, bad


def rand_gl(N, rnd, lo=-3, hi=3):
    return np.array([[rnd(lo, hi) for _ in range(N)] for _ in range(N)], dtype=object)


def even_el(A, a, N):
    M = np.zeros((N + 1, N + 1), dtype=object)
    M[:N, :N] = A
    M[N, N] = a
    return M


def odd_el(psi, chib, N):
    M = np.zeros((N + 1, N + 1), dtype=object)
    M[:N, N] = psi
    M[N, :N] = chib
    return M


def test_glN1(N, seed):
    rnd = lcg(seed)
    ev = [even_el(rand_gl(N, rnd), rnd(-3, 3), N) for _ in range(3)]
    od = [odd_el([rnd(-3, 3) for _ in range(N)], [rnd(-3, 3) for _ in range(N)], N) for _ in range(3)]
    t, b = jacobi_violations(ev, od, None)
    P("  gl(%d|1) supermatrices, random integer elements: graded Jacobi tested on %d ordered triples, violations %d"
      % (N, t, b))
    # sl: str = 0 closed
    ok = True
    for X in [(0, e) for e in ev] + [(1, o) for o in od]:
        for Y in [(0, e) for e in ev] + [(1, o) for o in od]:
            Z = sbr(X, Y)[1]
            if sum(Z[i, i] for i in range(N)) - Z[N, N] != 0:
                ok = False
    P("  every bracket has supertrace 0 (so [gl,gl] in sl(%d|1)):" % N, ok)


# ---------------------------------------------------------------- charge-1 identification with parameter s
class C1:
    """element (A, psi, chib): even part gl(N) acting on V by the DEFINING rep;
    {psi, chib} = psi chib + s (chib.psi) 1."""

    def __init__(self, A, psi, chib):
        self.A, self.psi, self.chib = A, psi, chib


def c1_bracket(x, y, s, N):
    # x, y homogeneous: ('e', A) / ('o', psi, chib)
    if x[0] == 'e' and y[0] == 'e':
        return ('e', x[1] @ y[1] - y[1] @ x[1])
    if x[0] == 'e' and y[0] == 'o':
        return ('o', x[1] @ y[1], -(y[2] @ x[1]))
    if x[0] == 'o' and y[0] == 'e':
        r = c1_bracket(y, x, s, N)
        return ('o', -r[1], -r[2])
    # odd-odd: symmetric
    A = np.outer(x[1], y[2]) + np.outer(y[1], x[2])
    c = (y[2] @ x[1]) + (x[2] @ y[1])
    I = np.zeros((N, N), dtype=object)
    for i in range(N):
        I[i, i] = 1
    return ('e', A + s * c * I)


def c1_eq(a, b):
    if a[0] != b[0]:
        return False
    return all(np.array_equal(np.array(u, dtype=object), np.array(v, dtype=object)) for u, v in zip(a[1:], b[1:]))


def c1_add(a, b, sign=1):
    return (a[0],) + tuple(u + sign * v for u, v in zip(a[1:], b[1:]))


def test_charge1(N, seed, svals):
    rnd = lcg(seed)
    ev = [('e', rand_gl(N, rnd)) for _ in range(2)]
    od = [('o', np.array([rnd(-3, 3) for _ in range(N)], dtype=object),
           np.array([rnd(-3, 3) for _ in range(N)], dtype=object)) for _ in range(3)]
    pool = ev + od
    for s in svals:
        bad = 0
        tested = 0
        bad_by = {}
        for X, Y, Z in itertools.product(pool, repeat=3):
            px, py = (X[0] == 'o'), (Y[0] == 'o')
            lhs = c1_bracket(X, c1_bracket(Y, Z, s, N), s, N)
            sg = -1 if (px and py) else 1
            rhs = c1_add(c1_bracket(c1_bracket(X, Y, s, N), Z, s, N), c1_bracket(Y, c1_bracket(X, Z, s, N), s, N), sg)
            tested += 1
            if not c1_eq(lhs, rhs):
                bad += 1
                key = X[0] + Y[0] + Z[0]
                bad_by[key] = bad_by.get(key, 0) + 1
        P("  N=%d  {psi,chib} = psi(x)chib + s (chib.psi) 1 with s = %s : triples %d, Jacobi violations %d %s"
          % (N, str(s), tested, bad, ("by parity " + str(bad_by)) if bad else ""))
    # homomorphism into sl(N|1) for s = -1
    def phi(x):
        if x[0] == 'e':
            trA = sum(x[1][i, i] for i in range(N))
            A = np.array(x[1], dtype=object) * Fr(1)
            for i in range(N):
                A[i, i] = A[i, i] - Fr(trA, N - 1)
            return (0, even_el(A, -Fr(trA, N - 1), N))
        return (1, odd_el(list(x[1]), list(x[2]), N))
    ok = True
    for X, Y in itertools.product(pool, repeat=2):
        lhs = phi(c1_bracket(X, Y, -1, N))
        rhs = sbr(phi(X), phi(Y))
        if lhs[0] != rhs[0] or not np.array_equal(lhs[1], rhs[1]):
            ok = False
    P("  N=%d  phi: (A,psi,chib) -> [[A - trA/(N-1), psi],[chib, -trA/(N-1)]] is a homomorphism onto sl(N|1) for s=-1:"
      % N, ok)
    # invariant form restricted to the even part
    ok2 = True
    for X, Y in itertools.product(ev, repeat=2):
        fx, fy = phi(X)[1], phi(Y)[1]
        Z = fx @ fy
        st = sum(Z[i, i] for i in range(N)) - Z[N, N]
        A, B = X[1], Y[1]
        trAB = sum((A @ B)[i, i] for i in range(N))
        trA = sum(A[i, i] for i in range(N))
        trB = sum(B[i, i] for i in range(N))
        if st != trAB - Fr(trA * trB, N - 1):
            ok2 = False
    P("  N=%d  str(phi(A) phi(B)) = tr(AB) - tr(A)tr(B)/(N-1) on random A,B:" % N, ok2,
      "  (on the centre: tr-form N=%d, str-form %s)" % (N, str(Fr(N) - Fr(N * N, N - 1))))


# ---------------------------------------------------------------- real form u(h|1), Gaussian integers
def test_real_form(m, G, Cm, seed):
    N = 2 ** m
    n = 2 * m
    rnd = lcg(seed)
    # basis of u(h): e_I (anti) and i e_I (self); random integer combination
    monos = []
    if N <= 8:
        for k in range(n + 1):
            for I in itertools.combinations(range(n), k):
                if rnd(0, 9) < 2 or len(monos) < 6:
                    monos.append((k, mono(G, I)))
    else:
        monos.append((0, mono(G, ())))
        for k in (1, 2, 3, 4, 5, 7, 8, 11, 14):
            I = tuple(sorted(set(rnd(0, n - 1) for _ in range(40)))[:k]) if k < 14 else tuple(range(n))
            monos.append((len(I), mono(G, I)))
    def rand_u():
        A = np.zeros((N, N), dtype=complex)
        for k, e in monos:
            c = rnd(-2, 2)
            if c == 0:
                continue
            if np.array_equal(e.T @ Cm, -(Cm @ e)):
                A = A + c * e
            else:
                A = A + 1j * c * e
        return A
    # Hermitian form: C_- itself when it is real symmetric (n = 6, 14); i*C_- when C_- is antisymmetric (n = 4)
    hc = Cm.astype(complex) if np.array_equal(Cm, Cm.T) else 1j * Cm.astype(complex)
    assert np.array_equal(hc, hc.conj().T)
    def in_u(A):
        return np.array_equal(A.conj().T @ hc + hc @ A, np.zeros((N, N), dtype=complex))
    def el_even(A, a):
        M = np.zeros((N + 1, N + 1), dtype=complex)
        M[:N, :N] = A
        M[N, N] = a
        return M
    def el_odd(psi):
        M = np.zeros((N + 1, N + 1), dtype=complex)
        M[:N, N] = psi
        M[N, :N] = 1j * (psi.conj() @ hc)
        return M
    def in_real_form(par, M):
        A = M[:N, :N]
        a = M[N, N]
        psi = M[:N, N]
        low = M[N, :N]
        if par == 0:
            return in_u(A) and (a + np.conj(a) == 0) and not psi.any() and not low.any()
        return (not A.any()) and a == 0 and np.array_equal(low, 1j * (psi.conj() @ hc))
    ev = [el_even(rand_u(), 1j * rnd(-3, 3)) for _ in range(3)]
    od = [el_odd(np.array([rnd(-2, 2) + 1j * rnd(-2, 2) for _ in range(N)], dtype=complex)) for _ in range(3)]
    ok_members = all(in_real_form(0, e) for e in ev) and all(in_real_form(1, o) for o in od)
    ok = True
    for X in [(0, e) for e in ev] + [(1, o) for o in od]:
        for Y in [(0, e) for e in ev] + [(1, o) for o in od]:
            Z = sbr(X, Y)
            if not in_real_form(Z[0], Z[1]):
                ok = False
    t, b = jacobi_violations(ev, od, None)
    P("  u(%d,%d|1) (h = C_- if symmetric, i C_- if antisymmetric; odd elements [[0,psi],[i psi^dagger h,0]], Gaussian-integer data, complex128 exact on small integers):"
      % (N // 2, N // 2))
    P("    samples lie in the real form:", ok_members, "; brackets stay in the real form:", ok,
      "; Jacobi triples %d violations %d" % (t, b))
    # G_a in u(h)?  E3A preserves u(h)?
    ga = all(in_u(g.astype(complex)) for g in G)
    P("    all G_a in u(C_-):", ga, " ; i*1 in u(C_-):", in_u(1j * np.eye(N, dtype=complex)))
    if n >= 3:
        g3 = G[0] @ G[1] @ G[2]
        F = rand_u()
        e3a = g3 @ F + F @ g3
        e3c = g3 @ F - F @ g3
        P("    {G_abc, F} in u(C_-) for F in u(C_-):", in_u(e3a.astype(complex)), " ; [G_abc,F] in u:", in_u(e3c.astype(complex)),
          " ; i[G_abc,F] in u:", in_u(1j * e3c))


# ---------------------------------------------------------------- osp(1|N)
def test_osp(m, G, Cm, Cp, seed):
    N = 2 ** m
    n = 2 * m
    rnd = lcg(seed)
    for name, C in (("C_+", Cp), ("C_-", Cm)):
        antis = np.array_equal(C, -C.T)
        # even part: monomials anti w.r.t. C
        basis = []
        for k in range(n + 1):
            for I in itertools.combinations(range(n), k):
                e = mono(G, I)
                if np.array_equal(e.T @ C, -(C @ e)):
                    basis.append(e)
                if len(basis) > 40 and N > 16:
                    break
        def rand_even():
            A = np.zeros((N, N), dtype=np.int64)
            for _ in range(4):
                A = A + rnd(-2, 2) * basis[rnd(0, len(basis) - 1)]
            return A
        ev = [rand_even() for _ in range(3)]
        od = [np.array([rnd(-3, 3) for _ in range(N)], dtype=np.int64) for _ in range(3)]
        # bracket of odd elements
        def oo(p, q):
            return (np.outer(p, q) + np.outer(q, p)) @ C
        in_alg = all(np.array_equal(oo(p, q).T @ C, -(C @ oo(p, q))) for p in od for q in od)
        # Jacobi odd-odd-odd: [{p,q},r] + cyclic = 0
        bad = 0
        tot = 0
        for p, q, r in itertools.product(od, repeat=3):
            v = oo(p, q) @ r + oo(q, r) @ p + oo(r, p) @ q
            tot += 1
            if v.any():
                bad += 1
        # Jacobi even-odd-odd: [X,{p,q}] = {Xp,q} + {p,Xq}
        bad2 = 0
        for X in ev:
            for p, q in itertools.product(od, repeat=2):
                lhs = X @ oo(p, q) - oo(p, q) @ X
                rhs = oo(X @ p, q) + oo(p, X @ q)
                if not np.array_equal(lhs, rhs):
                    bad2 += 1
        P("  single real spinor, {p,q} = (p q^T + q p^T) %s  (%s %s): bracket lands in the algebra of %s: %s ; "
          "odd^3 Jacobi violations %d/%d ; even-odd-odd violations %d"
          % (name, name, "antisymmetric" if antis else "symmetric", name, in_alg, bad, tot, bad2))


def equivariant_sym_maps_n6(G, Cm):
    """dimension of so(C_-)-equivariant symmetric bilinear maps R^8 x R^8 -> so(C_-), n = 6 (exact, mod p + structure)."""
    N = 8
    n = 6
    gens = []
    for k in range(n + 1):
        for I in itertools.combinations(range(n), k):
            e = mono(G, I)
            if np.array_equal(e.T @ Cm, -(Cm @ e)):
                gens.append(e)
    d = len(gens)                       # 28
    # coordinates on so: use gens as basis; express matrix M in so as vector via trace pairing
    # e_I e_J orthogonal: tr(e_I^T e_J) = N delta
    def coords(M):
        return [int(np.trace(g.T @ M)) // N for g in gens]
    pairs = [(i, j) for i in range(N) for j in range(i, N)]
    npair = len(pairs)                  # 36
    pidx = {p: k for k, p in enumerate(pairs)}
    nunk = npair * d
    rows = []
    # B(e_i,e_j) = sum_c b[(ij),c] gens[c];  condition: B(Xe_i,e_j) + B(e_i,Xe_j) - [X,B(e_i,e_j)] = 0
    adj = []
    for X in gens:
        ad = np.zeros((d, d), dtype=np.int64)
        for c, g in enumerate(gens):
            ad[:, c] = coords(X @ g - g @ X)
        adj.append(ad)
    use = gens  # all 28 generators
    for xi, X in enumerate(use):
        for (i, j) in pairs:
            # row block of size d
            blk = np.zeros((d, nunk), dtype=np.int64)
            for k in range(N):
                if X[k, i] != 0:
                    key = pidx[(min(k, j), max(k, j))]
                    for c in range(d):
                        blk[c, key * d + c] += X[k, i]
                if X[k, j] != 0:
                    key = pidx[(min(i, k), max(i, k))]
                    for c in range(d):
                        blk[c, key * d + c] += X[k, j]
            key = pidx[(i, j)]
            blk[:, key * d:(key + 1) * d] -= adj[xi]
            rows.append(blk)
    A = np.vstack(rows)
    r1 = rank_mod(A, 2147483629)
    r2 = rank_mod(A, 2147483549)
    P("  n=6: so(C_-)-equivariant symmetric maps R^8 x R^8 -> so(C_-) (28-dim): unknowns %d, constraint rank mod p1 %d, mod p2 %d"
      % (nunk, r1, r2), "-> solution space dimension", nunk - r1, "(rank = number of unknowns is exact: a mod-p rank is a lower bound)")
    return nunk - r1


def rank_mod(A, p):
    A = np.array(A, dtype=np.int64) % p
    rows, cols = A.shape
    r = 0
    for c in range(cols):
        if r >= rows:
            break
        piv = None
        nz = np.nonzero(A[r:, c])[0]
        if len(nz) == 0:
            continue
        piv = r + nz[0]
        if piv != r:
            A[[r, piv]] = A[[piv, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        nzr = np.nonzero(A[:, c])[0]
        for i in nzr:
            if i != r:
                A[i] = (A[i] - A[i, c] * A[r]) % p
        r += 1
    return r


def sp_kinetic_vanishes(m, G, Cp):
    """on the sp(C_+) subalgebra the anticommutator {G_jab, X} leaves sp(C_+): the E3A quadratic form tr(T {G,dT}) vanishes."""
    N = 2 ** m
    n = 2 * m
    basis = []
    for k in range(n + 1):
        for I in itertools.combinations(range(n), k):
            e = mono(G, I)
            if np.array_equal(e.T @ Cp, -(Cp @ e)):
                basis.append(e)
    g3 = G[0] @ G[1] @ G[2]
    in_sp = np.array_equal(g3.T @ Cp, -(Cp @ g3))
    allout = True
    allzero = True
    for X in basis:
        Y = g3 @ X + X @ g3
        # Y C-self-adjoint  <=>  orthogonal to sp under the trace form
        if not np.array_equal(Y.T @ Cp, Cp @ Y):
            allout = False
        for Z in basis[:10]:
            if np.trace(Z @ Y) != 0:
                allzero = False
    P("  n=%d: G_abc in sp(C_+): %s ; {G_abc, X} is C_+-self-adjoint for every basis X of sp(C_+) (%d elements): %s ; "
      "tr(Z {G_abc,X}) = 0 for Z,X in sp: %s" % (n, in_sp, len(basis), allout, allzero))


def test_128(G, Cm, Cp):
    N = 128
    n = 14
    rnd = lcg(77)
    P("")
    P("N = 128 structural tests (sparse integer data: sums of Clifford monomials + diagonal + identity multiple)")
    def rand_even():
        A = np.zeros((N, N), dtype=np.int64)
        for _ in range(4):
            k = rnd(0, 6)
            I = sorted(set(rnd(0, n - 1) for _ in range(k)))
            A = A + rnd(-2, 2) * mono(G, I)
        A = A + np.diag(np.array([rnd(-2, 2) for _ in range(N)], dtype=np.int64))
        A = A + rnd(1, 3) * np.eye(N, dtype=np.int64)
        return A
    ev = [('e', rand_even().astype(object)) for _ in range(2)]
    od = [('o', np.array([rnd(-3, 3) for _ in range(N)], dtype=object),
           np.array([rnd(-3, 3) for _ in range(N)], dtype=object)) for _ in range(2)]
    pool = ev + od
    for s in (-1, 0):
        bad = 0
        tested = 0
        for X, Y, Z in itertools.product(pool, repeat=3):
            px, py = (X[0] == 'o'), (Y[0] == 'o')
            lhs = c1_bracket(X, c1_bracket(Y, Z, s, N), s, N)
            sg = -1 if (px and py) else 1
            rhs = c1_add(c1_bracket(c1_bracket(X, Y, s, N), Z, s, N), c1_bracket(Y, c1_bracket(X, Z, s, N), s, N), sg)
            tested += 1
            if not c1_eq(lhs, rhs):
                bad += 1
        P("  N=128 charge-1 identification, s = %d: triples %d, Jacobi violations %d" % (s, tested, bad))
    P("  traces of the two even samples (non-zero, so the centre is exercised):",
      [int(sum(e[1][i, i] for i in range(N))) for e in ev])


def main():
    P("x670 part B(1) - candidate superalgebras; all arithmetic exact (integers / rationals / Gaussian integers).")
    res = {}
    for m in (2, 3, 7):
        res[m] = structure(m)
    P("")
    P("-" * 78)
    P("gl(N|1) / sl(N|1), complex (rational) form")
    for m, seed in ((2, 11), (3, 12)):
        N = 2 ** m
        test_glN1(N, seed)
        test_charge1(N, seed + 100, [-1, 0, 1, Fr(-1, N), -2])
    P("")
    P("real forms")
    for m, seed in ((2, 21), (3, 22)):
        G, sig, Cm, Cp = res[m]
        test_real_form(m, G, Cm, seed)
    P("")
    P("-" * 78)
    P("single real spinor candidates")
    for m, seed in ((2, 31), (3, 32), (7, 33)):
        G, sig, Cm, Cp = res[m]
        P(" n = %d" % (2 * m))
        test_osp(m, G, Cm, Cp, seed)
    G, sig, Cm, Cp = res[3]
    equivariant_sym_maps_n6(G, Cm)
    for m in (3,):
        G, sig, Cm, Cp = res[m]
        sp_kinetic_vanishes(m, G, Cp)
    G, sig, Cm, Cp = res[7]
    test_128(G, Cm, Cp)
    test_real_form(7, G, Cm, 23)
    with open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_B_algebra.txt", "w") as f:
        f.write("\n".join(OUT) + "\n")


if __name__ == "__main__":
    main()

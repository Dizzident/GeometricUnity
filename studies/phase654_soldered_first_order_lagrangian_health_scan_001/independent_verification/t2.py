import sys, random
from pencil import *
from sympy import QQ, symbols, Poly, gcd, factor, Matrix, Rational, ZZ
w = symbols('w')

def to_sym(M):
    return Matrix([[Rational(x.numerator, x.denominator) for x in r] for r in M])

def polydet(P, keep):
    """det of principal submatrix `keep` of pencil, as polynomial in w (exact, via DomainMatrix over QQ[w])"""
    R = QQ[w]
    rows = []
    for i in keep:
        row = []
        for k in keep:
            e = sum(Rational(P[o][i][k].numerator, P[o][i][k].denominator) * w ** o for o in range(len(P)))
            row.append(R.from_sympy(sympy.expand(e)))
        rows.append(row)
    D = DomainMatrix(rows, (len(keep), len(keep)), R)
    return Poly(R.to_sympy(D.det()), w)

def rot_generator(A, labels, with_h, s):
    """generator of rotation in the 1-2 plane on (T, h) coordinates (real matrix)"""
    nt = len(labels)
    n = nt + (10 if with_h else 0)
    L = [[Fr(0)] * n for _ in range(n)]
    idx = {l: i for i, l in enumerate(labels)}
    J = scal(A.blade([1, 2]), Fr(1, 2))
    # form part: D(dx^1) = s dx^2, D(dx^2) = -s dx^1
    for (j, m), i in idx.items():
        if j == 1:
            L[idx[(2, m)]][i] += s
        if j == 2:
            L[idx[(1, m)]][i] += -s
        c = brC(A, J, A.f(m))
        T = [{} for _ in range(N)]
        T[j] = c
        # coordinates
        for mm, val in c.items():
            ph = A.phase(A.grade[mm])
            x = val if ph[1] == 0 else (val[1], -val[0])
            assert x[1] == 0
            L[idx[(j, mm)]][i] += x[0]
    if with_h:
        hi = {ab: k for k, ab in enumerate(HIDX)}
        def Dv(a):
            # D(dx^a) as list of (coef, index)
            if a == 1:
                return [(s, 2)]
            if a == 2:
                return [(-s, 1)]
            return []
        for k, (a, b) in enumerate(HIDX):
            # h = h_ab (dx^a dx^b + dx^b dx^a) (a!=b) or dx^a dx^a ; basis tensor S_ab = sym
            # D S_ab = sum c S_{a'b} + c S_{ab'}; component bookkeeping in terms of tensor entries
            ten = {}
            entries = [(a, b)] if a == b else [(a, b), (b, a)]
            for (x, y) in entries:
                for c, x2 in Dv(x):
                    ten[(x2, y)] = ten.get((x2, y), 0) + c
                for c, y2 in Dv(y):
                    ten[(x, y2)] = ten.get((x, y2), 0) + c
            for (x, y), c in ten.items():
                if x <= y:
                    L[nt + hi[(x, y)]][nt + k] += c
    return L

def helicities(L, V):
    """V: list of basis vectors of an L-invariant subspace; returns eigenvalue multiset of L restricted"""
    if not V:
        return {}
    Vm = to_sym(V).T
    Lm = to_sym(L)
    LV = Lm * Vm
    M = (Vm.T * Vm).inv() * Vm.T * LV
    assert (Vm * M - LV).is_zero_matrix, 'subspace not rotation invariant'
    ev = M.eigenvals()
    return {str(k): v for k, v in ev.items()}

def quotient_hel(L, big, small):
    hb = helicities(L, big); hs = helicities(L, small)
    return {k: hb[k] - hs.get(k, 0) for k in hb if hb[k] - hs.get(k, 0)}

def gauge_vectors(nt, xi):
    out = []
    hi = {ab: k for k, ab in enumerate(HIDX)}
    for v in range(N):
        vec = [Fr(0)] * (nt + 10)
        for (a, b), k in hi.items():
            val = Fr(0)
            if a == v:
                val += xi[b]
            if b == v:
                val += xi[a]
            vec[nt + k] = val
        out.append(vec)
    return out

def analyse(P, nt, L, name, xi0, do_shells=True):
    n = len(P[0])
    random.seed(1)
    gk = n - rank(peval(P, Fr(7, 3)))
    gk2 = n - rank(peval(P, Fr(-5, 11)))
    print('[%s] size %d ; generic (off-shell) kernel: %d (second point %d)' % (name, n, gk, gk2))
    ls = local_structure(P, Fr(0), gk)
    print('   null cone: kernel %d ; chains of length >=1,>=2,...: %s' % (ls['kernel'], ls['chains_ge']))
    P0 = peval(P, Fr(0))
    ker = nullspace(P0)
    rows, C = toeplitz(P, Fr(0), 1)
    P1 = [[sum(P[o][i][k] * o * 0 ** (o - 1) if o >= 1 else 0 for o in range(len(P))) for k in range(n)] for i in range(n)]
    P1 = P[1]
    res = restrict(P1, ker)
    print('   residue form dP/dw on null kernel: inertia (p,q,z) =', inertia(res))
    if L is not None:
        # check invariance
        Lm = to_sym(L)
        for o in range(len(P)):
            Pm = to_sym(P[o])
            assert (Lm.T * Pm + Pm * Lm).is_zero_matrix, 'rotation does not commute'
        print('   helicities on null kernel:', helicities(L, ker))
        # radical of residue form within kernel
        rad_c = nullspace(res) if any(any(x != 0 for x in r) for r in res) else [[Fr(int(i == j)) for j in range(len(ker))] for i in range(len(ker))]
        rad = [[sum(c[a] * ker[a][i] for a in range(len(ker))) for i in range(n)] for c in rad_c]
        print('   radical dim %d, helicities on kernel/radical (simple states): %s' % (len(rad), quotient_hel(L, ker, rad)))
        if nt + 10 == n and gk == 4:
            gv = gauge_vectors(nt, xi0)
            for v in gv:
                assert all(sum(P0[i][k] * v[k] for k in range(n)) == 0 for i in range(n))
            print('   helicities on radical/gauge (chain heads): %s' % quotient_hel(L, rad, gv))
    if do_shells:
        hidx = list(range(nt, n))
        polys = []
        tries = 0
        dels = [(nt + 0, nt + 1, nt + 2, nt + 3), (nt + 0, nt + 3, nt + 6, nt + 8), (nt + 3, nt + 6, nt + 8, nt + 9), (nt+1, nt+2, nt+4, nt+7)] if gk == 4 else [()]
        for dl in dels:
            keep = [i for i in range(n) if i not in dl]
            sub = [[peval(P, Fr(7, 3))[i][k] for k in keep] for i in keep]
            if rank(sub) < len(keep):
                continue
            polys.append(polydet(P, keep))
        g = polys[0]
        for p in polys[1:]:
            g = gcd(g, p)
        print('   reduced characteristic polynomial (gcd of %d minors): %s' % (len(polys), factor(g.as_expr())))
        return g
    return None

if __name__ == '__main__':
    a = [Fr(1), Fr(0), Fr(0), Fr(1)]
    b = [Fr(1, 4), Fr(0), Fr(0), Fr(-1, 4)]
    # xi = a + w b ; in mostly-minus convention xi.xi = w ; (for s=-1 eta(xi,xi) = -w)
    which = sys.argv[1] if len(sys.argv) > 1 else 'main'
    if which == 'controls':
        A = Alg(1)
        eta = A.eta
        # linearised Einstein quadratic form  Q[k][l](xi) = sum h_k^{mn} G_lin(h_l)_{mn}
        def EHcoef():
            Emn = {}
            def Qat(xi):
                Q = [[Fr(0)] * 10 for _ in range(10)]
                for l in range(10):
                    h = hbasis(l)
                    def Riem(m, n, c, d):
                        return -Fr(1, 2) * (xi[n] * xi[c] * h[m][d] + xi[m] * xi[d] * h[n][c] - xi[m] * xi[c] * h[n][d] - xi[n] * xi[d] * h[m][c])
                    Ric = [[sum(eta[c] * Riem(c, m, c, n) for c in range(4)) for n in range(4)] for m in range(4)]
                    Rs = sum(eta[m] * Ric[m][m] for m in range(4))
                    Ein = [[Ric[m][n] - Fr(1, 2) * Rs * (eta[m] if m == n else 0) for n in range(4)] for m in range(4)]
                    for k in range(10):
                        hk = hbasis(k)
                        Q[k][l] = sum(hk[m][n] * eta[m] * eta[n] * Ein[m][n] for m in range(4) for n in range(4))
                return Q
            # as polynomial in w: evaluate at 3 points and interpolate
            vals = {}
            for w0 in (Fr(0), Fr(1), Fr(-1)):
                xi = [a[i] + w0 * b[i] for i in range(4)]
                vals[w0] = Qat(xi)
            P0 = vals[Fr(0)]
            P1 = [[(vals[Fr(1)][i][k] - vals[Fr(-1)][i][k]) / 2 for k in range(10)] for i in range(10)]
            P2 = [[(vals[Fr(1)][i][k] + vals[Fr(-1)][i][k]) / 2 - P0[i][k] for k in range(10)] for i in range(10)]
            return [P0, P1, P2]
        P = EHcoef()
        L = rot_generator(A, [], True, 1)
        analyse(P, 0, L, 'control: linearised second-order gravity', a)
        Z = [[Fr(0)] * 10 for _ in range(10)]
        P4 = [Z, P[0], P[1], P[2]]
        analyse(P4, 0, L, 'control: box x linearised gravity (pure fourth-order toy)', a)
        # scalar toy  [[kappa, w],[w,0]]
        Pt = [[[Fr(1), Fr(0)], [Fr(0), Fr(0)]], [[Fr(0), Fr(1)], [Fr(1), Fr(0)]]]
        analyse(Pt, 1, None, 'control: scalar t*box(phi) + t^2/2', a, do_shells=False)
        # auxiliary-field toy with EH: t.G(h) + t^2/2 (t symmetric tensor, 10 comps) -> (G_lin h)^2
        n = 20
        Gm = [[Fr(0)] * 10 for _ in range(10)]
        for k, (x, y) in enumerate(HIDX):
            Gm[k][k] = Fr(eta[x] * eta[y] * (1 if x == y else 2))
        Pa = []
        for o in range(3):
            M = [[Fr(0)] * n for _ in range(n)]
            for i in range(10):
                for k in range(10):
                    if o == 0:
                        M[i][k] = Gm[i][k]
                    M[i][10 + k] = P[o][i][k]
                    M[10 + k][i] = P[o][i][k]
            Pa.append(M)
        Lh = rot_generator(A, [], True, 1)
        Lb = [[Fr(0)] * n for _ in range(n)]
        for i in range(10):
            for k in range(10):
                Lb[i][k] = Lh[i][k]; Lb[10 + i][10 + k] = Lh[i][k]
        analyse(Pa, 10, Lb, 'control: auxiliary form t.G_lin(h) + t.t/2 (Ricci-squared type, no EH term)', a)
        sys.exit()
    for s in (1, -1):
        A = Alg(s)
        for mem in sys.argv[2].split(';'):
            for grades in ([1, 2], [0, 1, 2, 3, 4]):
                if which == 'r3' and len(grades) > 2:
                    continue
                Om = A.omega()
                op = {'E3A': lambda F: op_E3(A, F, 'A'),
                      'E3C': lambda F: op_E3(A, F, 'C'),
                      'E3A+E3C': lambda F: [add(x, y) for x, y in zip(op_E3(A, F, 'A'), op_E3(A, F, 'C'))],
                      'OmE3A': lambda F: [A.mul(Om, x) for x in op_E3(A, F, 'A')],
                      '2E3A+OmE3A': lambda F: [add(scal(x, 2), A.mul(Om, x)) for x in op_E3(A, F, 'A')],
                      'E3A+2OmE3A': lambda F: [add(x, scal(A.mul(Om, x), 2)) for x in op_E3(A, F, 'A')],
                      'first[G,C]': lambda F: op_first(A, F, {0: (Fr(1), Fr(0))}, 'C'),
                      'first[G,A]': lambda F: op_first(A, F, {0: (Fr(1), Fr(0))}, 'A'),
                      }[mem]
                B = build(A, op, grades)
                nsym = sum(1 for mu in range(N) for r in B['Ksym'][mu] for x in r if x != 0)
                nanti = sum(1 for mu in range(N) for r in B['A'][mu] for x in r if x != 0)
                ncoup = sum(1 for M in B['E'].values() for r in M for x in r if x != 0)
                print('\n##### signature sign %d, member %s, algebra grades %s: T fields %d ; kinetic sym entries %d, antisym entries %d, coupling entries %d'
                      % (s, mem, grades, B['nt'], nsym, nanti, ncoup))
                gsig = (sum(1 for i in range(B['nt']) if B['G'][i][i] > 0), sum(1 for i in range(B['nt']) if B['G'][i][i] < 0))
                print('   signature of g on T:', gsig)
                P = pencil_coeffs(B, a, b)
                L = rot_generator(A, B['labels'], True, s)
                g = analyse(P, B['nt'], L, '%s grades %s s=%d' % (mem, grades, s), a, do_shells=(len(grades) == 2 or '--shells' in sys.argv))
                # Schur complement series on h at the null cone
                nt = B['nt']
                K0 = to_sym([r[:nt] for r in P[0][:nt]]); K1 = to_sym([r[:nt] for r in P[1][:nt]])
                E = [to_sym([r[nt:] for r in P[o][:nt]]) for o in range(3)]
                print('   det K at null cone nonzero:', K0.det() != 0)
                K0i = K0.inv()
                Ki = [K0i, -K0i * K1 * K0i, K0i * K1 * K0i * K1 * K0i]
                S = []
                for o in range(3):
                    acc = sympy.zeros(10, 10)
                    for i in range(3):
                        for j in range(3):
                            k = o - i - j
                            if 0 <= k <= 2:
                                acc -= E[i].T * Ki[k] * E[j]
                    S.append(acc)
                # helicity-2 TT polarisations for xi along z: h_11 - h_22, h_12
                hi = {ab: k for k, ab in enumerate(HIDX)}
                for nm, comp in (('plus', {(1, 1): 1, (2, 2): -1}), ('cross', {(1, 2): 1})):
                    v = sympy.zeros(10, 1)
                    for ab, c in comp.items():
                        v[hi[ab]] = c
                    print('   Schur S(w) on TT %s: S0 h = 0: %s ; S1 h = 0: %s ; h.S2.h = %s' % (nm, (S[0] * v).is_zero_matrix, (S[1] * v).is_zero_matrix, (v.T * S[2] * v)[0]))

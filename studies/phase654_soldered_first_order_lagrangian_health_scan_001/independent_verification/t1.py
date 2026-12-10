from cl import *
from sympy.polys.matrices import DomainMatrix
from sympy import QQ
import random

def rank(rows):
    return DomainMatrix([[QQ(x.numerator, x.denominator) for x in r] for r in rows], (len(rows), len(rows[0])), QQ).rank()

for s in (1, -1):
    A = Alg(s)
    Om = A.omega()
    one = {0: (Fr(1), Fr(0))}
    iOm = scal(Om, I_)
    print('=== signature sign', s, ' Omega^2 =', A.mul(Om, Om))
    # pairing diagonal in blades
    offdiag = 0
    for a in range(16):
        for b in range(16):
            v = A.tr(A.mul(A.f(a), A.f(b)))
            if a != b and (v[0] != 0 or v[1] != 0):
                offdiag += 1
            if a == b:
                assert v[1] == 0
    print('off-diagonal trace-form entries (any blade pair):', offdiag)
    print('pairing signs -ReTr f_J^2 by grade:', {g: sorted(set(int(A.pr(A.f(m), A.f(m))) for m in range(16) if A.grade[m] == g)) for g in range(5)})
    ops = {}
    for Pn, P in (('G', one), ('OmG', Om)):
        for k in 'CA':
            ops['first[%s,%s]' % (Pn, k)] = (lambda F, P=P, k=k: op_first(A, F, P, k))
            for Qn, Q in (('G2', one), ('iOmG2', iOm)):
                for k3 in 'CA':
                    ops['second[%s,%s;%s,%s]' % (Pn, k, Qn, k3)] = (lambda F, P=P, k=k, Q=Q, k3=k3: op_second(A, F, P, k, Q, k3))
    ops['E3A'] = lambda F: op_E3(A, F, 'A')
    ops['E3C'] = lambda F: op_E3(A, F, 'C')
    labels, forms = one_form_basis(A, range(5))
    inputs = []
    for a in range(N):
        for b in range(a + 1, N):
            for m in range(16):
                F = [[{} for _ in range(N)] for _ in range(N)]
                F[a][b] = A.f(m)
                F[b][a] = scal(A.f(m), -1)
                inputs.append((a, b, m, F))
    mats = {}
    for name, op in ops.items():
        bad = 0
        nonreal = 0
        rows = []
        for (a, b, m, F) in inputs:
            out = op(F)
            for j in range(N):
                for mm in out[j]:
                    if (A.grade[mm] + A.grade[m]) % 2 == 0:
                        bad += 1
            try:
                rows.append(coords(A, out, labels))
            except AssertionError:
                nonreal += 1
                rows.append([Fr(0)] * len(labels))
        mats[name] = rows
        # entries of <T,O(F)> with T, F both degree-2 valued
        nz22 = 0
        for (a, b, m, F), r in zip(inputs, rows):
            if A.grade[m] != 2:
                continue
            for (j, mm), x in zip(labels, r):
                if A.grade[mm] == 2 and x != 0:
                    nz22 += 1
        print('%-26s parity-preserving output terms: %d  non-real outputs: %d  deg2->deg2 entries: %d  rank %d' % (name, bad, nonreal, nz22, rank(rows)))
    base = [n for n in ops if not n.startswith('E3')]
    flat = [sum(mats[n], []) for n in base]
    print('number of base ops', len(base), 'span dimension (4D analogue):', rank(flat))
    for e in ('E3A', 'E3C'):
        print(e, 'in span of base ops:', rank(flat + [sum(mats[e], [])]) == rank(flat))
    # solve E3A in terms of the three named ops
    for e, names in (('E3A', ['first[G,C]', 'second[G,C;G2,C]', 'second[G,A;G2,A]']), ('E3C', ['first[G,A]', 'second[G,C;G2,A]', 'second[G,A;G2,C]'])):
        import sympy
        M = sympy.Matrix([[sympy.Rational(x.numerator, x.denominator) for x in sum(mats[n], [])] for n in names]).T
        v = sympy.Matrix([sympy.Rational(x.numerator, x.denominator) for x in sum(mats[e], [])])
        sol = (M.T * M).inv() * M.T * v
        print(e, '=', list(zip(sol, names)), ' residual zero:', (M * sol - v).is_zero_matrix)
    # calibration of E3A on linearised Riemann
    random.seed(5)
    h = [[Fr(0)] * 4 for _ in range(4)]
    for a in range(4):
        for b in range(a, 4):
            h[a][b] = h[b][a] = Fr(random.randint(-5, 5))
    xi = [Fr(random.randint(1, 5)) for _ in range(4)]
    F = riem_lin(A, h, xi)
    out = op_E3(A, F, 'A')
    eta = A.eta
    def Riem(m, n, c, d):
        return -Fr(1, 2) * (xi[n] * xi[c] * h[m][d] + xi[m] * xi[d] * h[n][c] - xi[m] * xi[c] * h[n][d] - xi[n] * xi[d] * h[m][c])
    Ric = [[sum(eta[c] * Riem(c, m, c, n) for c in range(4)) for n in range(4)] for m in range(4)]
    Rs = sum(eta[m] * Ric[m][m] for m in range(4))
    Ein = [[Ric[m][n] - Fr(1, 2) * Rs * (eta[m] if m == n else 0) for n in range(4)] for m in range(4)]
    ok = True
    grades = set()
    ratio = set()
    for j in range(4):
        for mm, c in out[j].items():
            grades.add(A.grade[mm])
        for k in range(4):
            c = out[j].get(1 << k, (Fr(0), Fr(0)))
            # compare with Ein_{jk} gamma^k = Ein_jk eta_k gamma_k
            tgt = Ein[j][k] * eta[k]
            if tgt != 0:
                ratio.add(c[0] / tgt)
            elif c[0] != 0:
                ok = False
    print('E3A(Riem_lin) grades present:', grades, ' ratio to Einstein_{jk} gamma^k:', ratio, ok)
    outC = op_E3(A, F, 'C')
    print('E3C(Riem_lin) zero:', all(not x for x in outC))
    outO = op_E3(A, F, 'A', P=None)

"""Non-zero invariant background  T0 = c1*theta + c2*Omega*theta  on a maximally symmetric 4D space of curvature K.
Reduced action density (per unit volume, orthonormal frame):
   L(c;K) = K*ell(c) + beta*V3(c) + kappa*V2(c)
 ell(c)  = g(T0, O(F_K))/K           F_K,ab = (K/2) gamma_a gamma_b
 V3(c)   = (1/3) g(T0, O([T0,T0]))   [S,T]_ab = [S_a,T_b]-[S_b,T_a]  (beta = 1; beta=1/2 if the draft's bracket is T^T-normalised)
 V2(c)   = (1/2) g(T0,T0)
(the 1/2 d_B T term drops: theta is covariantly constant)."""
from cl import *
import sympy
from sympy import symbols, Rational, solve, factor, expand, Matrix

def R_(x):
    return Rational(x.numerator, x.denominator)

c1, c2, K, kap, beta = symbols('c1 c2 K kappa beta', real=True)

for s in (1, -1):
    A = Alg(s)
    Om = A.omega()
    one = {0: (Fr(1), Fr(0))}
    def chainE3(F, P, kind):
        if kind == 'A':
            parts = [(Fr(1, 2), op_first(A, F, P, 'C')), (Fr(-1, 4), op_second(A, F, P, 'C', one, 'C')), (Fr(1, 4), op_second(A, F, P, 'A', one, 'A'))]
        else:
            parts = [(Fr(-1, 2), op_first(A, F, P, 'A')), (Fr(1, 4), op_second(A, F, P, 'C', one, 'A')), (Fr(1, 4), op_second(A, F, P, 'A', one, 'C'))]
        out = [{} for _ in range(N)]
        for cf, o in parts:
            out = [add(x, scal(y, cf)) for x, y in zip(out, o)]
        return out
    members = {
        'E3A': lambda F: op_E3(A, F, 'A'),
        'E3C': lambda F: op_E3(A, F, 'C'),
        'OmE3A(chain)': lambda F: chainE3(F, Om, 'A'),
        'OmE3C(chain)': lambda F: chainE3(F, Om, 'C'),
        'first[G,C]': lambda F: op_first(A, F, one, 'C'),
        'first[G,A]': lambda F: op_first(A, F, one, 'A'),
        'first[OmG,C]': lambda F: op_first(A, F, Om, 'C'),
        'first[OmG,A]': lambda F: op_first(A, F, Om, 'A'),
        'second[G,C;G2,C]': lambda F: op_second(A, F, one, 'C', one, 'C'),
        'second[G,A;G2,A]': lambda F: op_second(A, F, one, 'A', one, 'A'),
        'second[G,C;G2,A]': lambda F: op_second(A, F, one, 'C', one, 'A'),
        'second[G,A;G2,C]': lambda F: op_second(A, F, one, 'A', one, 'C'),
    }
    theta = [A.gam(j) for j in range(N)]
    Oth = [A.mul(Om, A.gam(j)) for j in range(N)]
    taus = [theta, Oth]
    labels, forms = one_form_basis(A, range(5))
    coords(A, theta, labels); coords(A, Oth, labels)  # both in the real form
    FK = [[scal(A.mul(A.gam(a), A.gam(b)), Fr(1, 2)) if a != b else {} for b in range(N)] for a in range(N)]
    print('\n================ signature sign', s)
    print('g(theta,theta) =', g1(A, theta, theta), ' g(Om theta, Om theta) =', g1(A, Oth, Oth), ' g(theta,Om theta) =', g1(A, theta, Oth))
    # check chain E3A == direct E3A on all inputs
    diff = 0
    for a in range(N):
        for b in range(a + 1, N):
            for m in range(16):
                F = [[{} for _ in range(N)] for _ in range(N)]
                F[a][b] = A.f(m); F[b][a] = scal(A.f(m), -1)
                x = chainE3(F, one, 'A'); y = op_E3(A, F, 'A')
                if any(add(u, v, (Fr(-1), Fr(0))) for u, v in zip(x, y)):
                    diff += 1
    print('chain E3A vs direct E3A mismatches:', diff)
    data = {}
    for name, op in members.items():
        cs = [c1, c2]
        ell = sum(cs[i] * R_(g1(A, taus[i], op(FK))) for i in range(2))
        V3 = 0
        for i in range(2):
            for j in range(2):
                for k in range(2):
                    V3 += Rational(1, 3) * cs[i] * cs[j] * cs[k] * R_(g1(A, taus[i], op(bracket11(A, taus[j], taus[k]))))
        V2 = Rational(1, 2) * sum(cs[i] * cs[j] * R_(g1(A, taus[i], taus[j])) for i in range(2) for j in range(2))
        # gradient functional on all 64 basis directions b: coefficients
        grad = []
        for bform in forms:
            gK = R_(g1(A, bform, op(FK)))
            g3 = 0
            for j in range(2):
                for k in range(2):
                    val = g1(A, bform, op(bracket11(A, taus[j], taus[k]))) + g1(A, taus[j], op(bracket11(A, bform, taus[k]))) + g1(A, taus[j], op(bracket11(A, taus[k], bform)))
                    g3 += Rational(1, 3) * cs[j] * cs[k] * R_(val)
            g2 = sum(cs[i] * R_(g1(A, bform, taus[i])) for i in range(2))
            grad.append(K * gK + beta * g3 + kap * g2)
        # project: gradient must be in span of the two invariant covectors b -> g(b,tau_i)
        cov = [[R_(g1(A, bform, taus[i])) for bform in forms] for i in range(2)]
        n0 = [R_(g1(A, taus[i], taus[i])) for i in range(2)]
        nn = [sum(x * x for x in cov[i]) for i in range(2)]
        alpha_ = [sum(grad[b] * cov[i][b] for b in range(len(forms))) / nn[i] for i in range(2)]
        comp = [alpha_[i] * n0[i] for i in range(2)]  # = d/dc_i
        resid = [expand(grad[b] - sum(alpha_[i] * cov[i][b] for i in range(2))) for b in range(len(forms))]
        nonzero_resid = [r for r in resid if r != 0]
        Lred = K * ell + beta * V3 + kap * V2
        chk = [expand(comp[i] - sympy.diff(Lred, cs[i])) for i in range(2)]
        print('\n--- member', name)
        print('   ell(c) =', ell, '   [Einstein-Hilbert-type coefficient: L contains K*ell ; R = 12 K]')
        print('   V3(c) =', factor(V3), '   V2(c) =', factor(V2))
        print('   gradient outside the invariant span (non-zero components):', len(nonzero_resid), '; d/dc matches reduced action:', chk == [0, 0])
        # equations: T-equation dL/dc_i = 0 ; metric (scale) equation  K*ell + beta*V3 + 2*kappa*V2 = 0
        eqs = [sympy.diff(Lred, c1), sympy.diff(Lred, c2), K * ell + beta * V3 + 2 * kap * V2]
        sol = solve(eqs, [c1, c2, K], dict=True)
        print('   solutions (c1,c2,K) of T-equation + metric scale equation:', sol)
        solflat = solve([e.subs(K, 0) for e in eqs], [c1, c2], dict=True)
        print('   flat (K=0) solutions:', solflat)
        data[name] = (ell, V3, V2)
    # the family (alpha + beta' Omega) E3A
    al, be = symbols('alpha b', real=True)
    ell = al * data['E3A'][0] + be * data['OmE3A(chain)'][0]
    V3 = al * data['E3A'][1] + be * data['OmE3A(chain)'][1]
    V2 = data['E3A'][2]
    Lred = K * ell + beta * V3 + kap * V2
    eqs = [sympy.diff(Lred, c1), sympy.diff(Lred, c2), K * ell + beta * V3 + 2 * kap * V2]
    print('\n--- family (alpha + b Omega) E3A : ell =', ell, ' V3 =', factor(V3), ' V2 =', V2)
    sol = solve(eqs, [c1, c2, K], dict=True)
    print('   solutions:', sol)
    for cond in ({be: al}, {be: -al}, {al: 0}, {be: 0}, {kap: 0}):
        print('   special case', cond, ':', solve([e.subs(cond) for e in eqs], [c1, c2, K], dict=True))

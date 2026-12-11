"""Part 3 (d): exact check in the tangent-only setting Cl(1,3) (sympy, symbolic K and x).
Metric g = Om^2 eta, Om = 1/(1 + (K/4) eta(x,x)) (constant curvature K), frame e^a = Om dx^a."""
import sympy as sp
out = open('out_part3.txt', 'w')
def P(*a):
    s = ' '.join(str(x) for x in a); print(s, flush=True); out.write(s + '\n')
K, x = sp.symbols('K x', real=True)
X = sp.symbols('x0:4', real=True)
I = sp.I
s0 = sp.eye(2); s1 = sp.Matrix([[0, 1], [1, 0]]); s2 = sp.Matrix([[0, -I], [I, 0]]); s3 = sp.Matrix([[1, 0], [0, -1]])
kron = sp.kronecker_product
for eps in (1, -1):
    eta = sp.diag(1, -1, -1, -1)
    g0 = kron(s3, s0); gs = [kron(I * s2, s) for s in (s1, s2, s3)]     # Dirac: g0^2 = 1, gi^2 = -1
    gam = [g0] + gs
    if eps == -1: gam = [I * g for g in gam]
    for a in range(4):
        for b in range(4):
            assert (gam[a] * gam[b] + gam[b] * gam[a] - 2 * eps * eta[a, b] * sp.eye(4)).is_zero_matrix
    gup = [sum((eta[a, b] * gam[b] for b in range(4)), sp.zeros(4, 4)) for a in range(4)]   # gamma^a = eta^{ab} gamma_b (eta diagonal +-1)
    Om = 1 / (1 + K / 4 * sum(eta[a, a] * X[a] ** 2 for a in range(4)))
    phi = sp.log(Om)
    dphi = [sp.diff(phi, X[m]) for m in range(4)]
    # frame e^a_mu = Om delta^a_mu ; omega_{ab,mu} = d_b phi eta_{a mu} - d_a phi eta_{b mu}
    e = lambda a, mu: Om if a == mu else 0
    om = lambda a, b, mu: dphi[b] * eta[a, mu] - dphi[a] * eta[b, mu]            # omega_{ab} lower frame indices
    om_ud = lambda a, b, mu: eta[a, a] * om(a, b, mu)                              # omega^a_b
    # torsion: d e^a + omega^a_b ^ e^b
    tors = 0
    for a in range(4):
        for mu in range(4):
            for nu in range(4):
                t = sp.diff(e(a, nu), X[mu]) - sp.diff(e(a, mu), X[nu]) + sum(om_ud(a, b, mu) * e(b, nu) - om_ud(a, b, nu) * e(b, mu) for b in range(4))
                tors += sp.simplify(t) ** 2
    # curvature R^a_b = d omega^a_b + omega^a_c ^ omega^c_b ; check R_{ab} = K e_a ^ e_b
    ok = True
    for a in range(4):
        for b in range(4):
            for mu in range(4):
                for nu in range(mu + 1, 4):
                    Rab = sp.diff(om_ud(a, b, nu), X[mu]) - sp.diff(om_ud(a, b, mu), X[nu]) + sum(om_ud(a, c, mu) * om_ud(c, b, nu) - om_ud(a, c, nu) * om_ud(c, b, mu) for c in range(4))
                    Rlow = eta[a, a] * Rab
                    target = K * (eta[a, a] * e(a, mu) * eta[b, b] * e(b, nu) - eta[a, a] * e(a, nu) * eta[b, b] * e(b, mu))
                    if sp.simplify(Rlow - target) != 0: ok = False
    P(f"\nClifford convention {{g_a,g_b}} = 2*({eps})*eta_ab, eta = diag(+,-,-,-):")
    P(f"  torsion of omega vanishes: {tors == 0};  R_ab = K e_a ^ e_b (constant curvature K, scalar curvature 12K): {ok}")
    # spin connection B_mu = (eps/4) omega_{ab,mu} gamma^a gamma^b  (sign fixed by requiring [B, gamma_c] e^c = omega^b_c e^c gamma_b, i.e. d_B theta = torsion)
    B = [sum((sp.Rational(1, 4) * eps * om(a, b, mu) * gup[a] * gup[b] for a in range(4) for b in range(4)), sp.zeros(4, 4)) for mu in range(4)]
    th = [sum((e(a, mu) * gam[a] for a in range(4)), sp.zeros(4, 4)) for mu in range(4)]
    dBth = 0
    for mu in range(4):
        for nu in range(mu + 1, 4):
            Mx = sp.diff(th[nu], X[mu]) - sp.diff(th[mu], X[nu]) + (B[mu] * th[nu] - th[nu] * B[mu]) - (B[nu] * th[mu] - th[mu] * B[nu])
            dBth += sum(abs(sp.simplify(v)) for v in Mx)
    P(f"  with B = ({eps}/4) omega_ab gamma^a gamma^b:  d_B theta = 0 (theta = e^a gamma_a): {dBth == 0}")
    def curv(A):
        res = {}
        for mu in range(4):
            for nu in range(mu + 1, 4):
                res[(mu, nu)] = (sp.diff(A[nu], X[mu]) - sp.diff(A[mu], X[nu]) + A[mu] * A[nu] - A[nu] * A[mu]).applyfunc(sp.simplify)
        return res
    FB = curv(B)
    G2 = {(mu, nu): sum((e(a, mu) * e(b, nu) * (gam[a] * gam[b] - gam[b] * gam[a]) / 2 for a in range(4) for b in range(4)), sp.zeros(4, 4)) for mu in range(4) for nu in range(mu + 1, 4)}   # Gamma2 = sum_{a<b} e^a^e^b g_a g_b
    thth = {(mu, nu): th[mu] * th[nu] - th[nu] * th[mu] for mu in range(4) for nu in range(mu + 1, 4)}   # (theta ^ theta)_{mu nu}
    c1 = all((thth[k] - 2 * G2[k]).applyfunc(sp.simplify).is_zero_matrix for k in G2)
    P(f"  theta ^ theta (wedge with matrix product) = 2 Gamma2: {c1};  graded bracket [theta,theta] = 2 theta^theta = 4 Gamma2")
    # F_B = cB * Gamma2
    cB = None
    for k in G2:
        for i in range(16):
            if G2[k][i] != 0:
                cB = sp.simplify(FB[k][i] / G2[k][i]); break
        if cB is not None: break
    c2 = all((FB[k] - cB * G2[k]).applyfunc(sp.simplify).is_zero_matrix for k in G2)
    P(f"  F_B = ({cB}) * Gamma2: {c2}")
    A = [B[mu] + x * th[mu] for mu in range(4)]
    FA = curv(A)
    coef = sp.simplify(cB + 2 * x ** 2)
    c3 = all((FA[k] - coef * G2[k]).applyfunc(sp.simplify).is_zero_matrix for k in G2)
    sol = sp.solve(coef, K)
    P(f"  F_(B + x theta) = ({coef}) * Gamma2: {c3};  flat (Cartan connection) iff K = {sol}")
    # displacement equation of an action <T, O(F_B + (1/2) d_B T + c3 [T,T])>, T = x theta, [T,T] graded bracket: reduced function
    c3s = sp.Symbol('c3')
    # <theta, O(Gamma2)> =: N (operator dependent, nonzero for E3A); <theta,O(F_B)> = cB*N, <theta, O([theta,theta])> = 4N
    Nn = sp.Symbol('N')
    f = x * cB * Nn + c3s * x ** 3 * 4 * Nn
    eq = sp.diff(f, x)
    for cc, lab in ((sp.Rational(1, 3), "phase655: (1/3)[T,T], [T,T] = 2 T^T  (i.e. (2/3) T^T)"), (sp.Rational(1, 6), "(1/6)[T,T] = (1/3) T^T  (eq 12.4 reading)")):
        Ks = sp.solve(eq.subs(c3s, cc), K)
        P(f"  kappa = 0 displacement equation d/dx [x <theta,O(F_B)> + c3 x^3 <theta,O([theta,theta])>] = 0 with {lab}: K = {Ks}   (flat Cartan value {sol})")
    # E3A value of N in this setting: E3A(w)_j = - sum_{a<b} {Gamma_jab, w^ab}; pairing <s,t> = sum_j eta^jj (-1/4) tr(s_j t_j)
    def G3(j, a, b):
        if len({j, a, b}) < 3: return sp.zeros(4, 4)
        return gam[j] * gam[a] * gam[b]
    N_val = 0
    for j in range(4):
        Ej = sp.zeros(4, 4)
        for a in range(4):
            for b in range(a + 1, 4):
                w = eta[a, a] * eta[b, b] * gam[a] * gam[b]       # (Gamma2)^{ab} in the orthonormal frame
                Ej -= G3(j, a, b) * w + w * G3(j, a, b)
        N_val += eta[j, j] * (-(gam[j] * Ej).trace() / 4)
    P(f"  <theta, E3A(Gamma2)> = {sp.simplify(N_val)}  (phase655 normalisation: 24 a with a(E3A) = -1 for eps=+1); so <theta,E3A(F_B)> = {sp.simplify(cB*N_val)} and <theta,E3A([theta,theta])> = {sp.simplify(4*N_val)}")
out.close()

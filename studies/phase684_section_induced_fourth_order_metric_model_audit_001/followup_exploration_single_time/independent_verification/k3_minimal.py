"""Minimal-principal-series (N-invariant character) symbols of scalar, one-form (rough & Hodge), Dirac.
Wave f = exp(kappa(log)) : E_a f = kappa_a f, kappa_a = i k_a - div(E_a)/2  (unitary/tempered iff k real), k_T = -omega.
"""
import sympy as sp
from core import Model, Cl
l, H = sp.symbols('l H', positive=True)
w = sp.symbols('omega')
def run(n):
    m = Model(n, l, H); d = m.dim
    ks = sp.symbols(f'k1:{n}', real=True)
    kap = [sp.Integer(0)] * d
    kap[m.idx[('T',)]] = -sp.I * w - m.div[m.idx[('T',)]] / 2
    for r in range(n - 1):
        a = m.idx[('V', r)]; kap[a] = sp.I * ks[r] - m.div[a] / 2
    k2 = sum(x**2 for x in ks)
    # scalar: box f = eta^{ab}(kap_a kap_b - Gamma^c_{ab} kap_c) f
    box = sum(m.eta[a] * (kap[a]**2 - sum(m.GamUp(c, a, a) * kap[c] for c in range(d))) for a in range(d))
    box = sp.expand(box)
    msc = sp.simplify(box - (w**2 - k2))   # box = omega^2 - k^2 - m^2  => m^2 = -msc
    print(f"n={n}: scalar: box = omega^2 - |k|^2 - m^2 with m^2 =", sp.simplify(-msc), "  (|k|^2 = |nu|^2/L)")
    # one-form rough Laplacian
    G = m.covector_conn()
    B = sp.zeros(d, d)
    for a in range(d):
        Da = kap[a] * sp.eye(d) + G[a]
        B += m.eta[a] * Da * Da
        for c in range(d):
            B -= m.eta[a] * m.GamUp(c, a, a) * (kap[c] * sp.eye(d) + G[c])
    B = B.applyfunc(sp.expand)
    Q = (B - (w**2 - k2) * sp.eye(d)).applyfunc(sp.simplify)   # constant matrix?
    free = set().union(*[e.free_symbols for e in Q]) - {l, H}
    print("  one-form rough: B = (omega^2-|k|^2) 1 + Q ; Q depends on (omega,k)?", bool(free), "; Q diagonal?", Q.is_diagonal())
    Ric = m.ricci()
    RicMixed = sp.Matrix(d, d, lambda b, c: Ric[b, c] * m.eta[c])  # (Ric A)_b = Ric_b^c A_c
    QH = (Q - RicMixed).applyfunc(sp.simplify)  # Hodge wave operator: nabla^2 A - Ric A = 0
    def summarize(M, name):
        out = {}
        for a in range(d):
            out.setdefault(m.labels[a][0], set()).add(sp.simplify(-M[a, a]))
        print(f"  {name}: m^2 by leg type:", out, " offdiag zero:", M.is_diagonal())
    summarize(Q, "ROUGH  (nabla^a nabla_a A = 0)")
    summarize(QH, "HODGE  ((d delta + delta d) A = 0)")
    # K-invariance of Q: commute with so(n) acting on legs? (checked indirectly: equal within K-irreducible leg sets)
    # Dirac
    cl = Cl(m.eta)
    T = {}
    Dsym = {}
    for a in range(d):
        ga = cl.genup(a)
        if kap[a] != 0: Dsym = cl.add(Dsym, cl.scal(ga, kap[a]))
        for b in range(d):
            for c in range(d):
                co = m.Gam[b][a][c]
                if co == 0: continue
                term = cl.mul(ga, cl.mul(cl.genup(b), cl.genup(c)))
                T = cl.add(T, cl.scal(term, co / 4))
    Mfull = cl.add(Dsym, T)                       # Dirac symbol: D(f psi0) = f Mfull psi0
    lin = {}
    for a in range(d):
        kk = sp.simplify((kap[a] + m.div[a] / 2) / sp.I) if kap[a] != 0 else 0
        if kk != 0: lin = cl.add(lin, cl.scal(cl.genup(a), sp.I * kk))
    Tc = cl.add(Mfull, lin, -1)                   # Mfull = i gamma.k + Tc
    grades = sorted({bin(A).count('1') for A in Tc})
    print("  Dirac symbol = i gamma^a k_a + Tc; grades in Tc:", grades, " #terms:", len(Tc))
    legs = sorted({m.labels[k][0] for A in Tc for k in range(d) if A >> k & 1})
    print("   legs involved in Tc:", legs, "; depends on H?", any(H in sp.sympify(v).free_symbols for v in Tc.values()))
    T2 = cl.mul(Tc, Tc)
    print("   Tc^2 =", {A: v for A, v in T2.items()} if len(T2) < 6 else f"{len(T2)} terms (NOT scalar)")
    M2 = cl.mul(Mfull, Mfull)
    print("   (Dirac symbol)^2 =", {A: sp.factor(v) for A, v in M2.items()} if len(M2) < 6 else f"{len(M2)} terms")
    # Lichnerowicz check: D^2 = box_spin - R/4
    S = []
    for a in range(d):
        Sa = {}
        for b in range(d):
            for c in range(d):
                co = m.Gam[b][a][c]
                if co != 0: Sa = cl.add(Sa, cl.scal(cl.mul(cl.genup(b), cl.genup(c)), co / 4))
        S.append(Sa)
    one = {0: sp.Integer(1)}
    Bs = {}
    for a in range(d):
        Da = cl.add(cl.scal(one, kap[a]), S[a])
        Bs = cl.add(Bs, cl.scal(cl.mul(Da, Da), m.eta[a]))
        for c in range(d):
            g = m.eta[a] * m.GamUp(c, a, a)
            if g != 0: Bs = cl.add(Bs, cl.scal(cl.add(cl.scal(one, kap[c]), S[c]), -g))
    R = sp.simplify(sum(m.eta[a] * Ric[a, a] for a in range(d)))
    chk = cl.add(cl.add(M2, Bs, -1), cl.scal(one, R / 4))
    print("   Lichnerowicz residual D^2 - (box - R/4):", chk)
    # Hamiltonian: omega psi = Ham psi, Ham = i gamma^T... : Mfull = gamma^T(-i omega) + rest ; gamma^T gamma^T = -1
    t = m.idx[('T',)]
    rest = cl.add(Mfull, cl.scal(cl.genup(t), -sp.I * w), -1)
    Ham = cl.scal(cl.mul(cl.genup(t), rest), -sp.I)      # -i w g^T psi = -rest psi -> w psi = Ham psi (g^T g^T=-1)
    print("   Hamiltonian Hermitian (k real)? residual Ham - Ham^dagger:", cl.add(Ham, cl.dagger(Ham), -1))
    print("   Ham^2 =", {A: sp.factor(v) for A, v in cl.mul(Ham, Ham).items()})
    return m
for n in (2, 3, 4):
    run(n)

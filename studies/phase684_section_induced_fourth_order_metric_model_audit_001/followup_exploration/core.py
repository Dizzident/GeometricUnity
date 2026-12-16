# core.py - fixed flat Y: pulled-back metric of a section g(x) and the Euler-Lagrange tensor of the induced volume.
# gamma_ab = g_ab + L[tr(g^-1 d_a g g^-1 d_b g) - lam tr(g^-1 d_a g) tr(g^-1 d_b g)]   (flat gamma_0: nabla^0 = d)
# E/Lag = Pt - d_c Pit^c - Pit^c d_c log Lag,  Lag = sqrt|det gamma|  (all rational in g, dg, ddg)
import sympy as sp
L, lam = sp.symbols('L lam', real=True)
def induced(g, X, Lv=L, lv=lam):
    gi = g.inv()
    A = [g.diff(x) for x in X]
    M = [ (gi*a) for a in A]
    n = len(X)
    gam = sp.zeros(n, n)
    for a in range(n):
        for b in range(a, n):
            v = g[a, b] + Lv*((M[a]*M[b]).trace() - lv*M[a].trace()*M[b].trace())
            gam[a, b] = v; gam[b, a] = v
    return gam, gi, A, M
def EL_over_Lag(g, X, Lv=L, lv=lam, simp=sp.simplify):
    n = len(X)
    gam, gi, A, M = induced(g, X, Lv, lv)
    gam = gam.applyfunc(simp)
    W = gam.inv().applyfunc(simp)
    P = W/2
    for a in range(n):
        for b in range(n):
            if W[a, b] == 0: continue
            P += (Lv/2)*W[a, b]*(-M[a]*M[b]*gi - M[b]*M[a]*gi + lv*(M[b].trace()*M[a]*gi + M[a].trace()*M[b]*gi))
    Pi = []
    for c in range(n):
        S = sp.zeros(n, n)
        for b in range(n):
            if W[c, b] == 0: continue
            S += Lv*W[c, b]*(M[b]*gi - lv*M[b].trace()*gi)
        Pi.append(S)
    dlog = [sum(W[a, b]*gam[a, b].diff(x) for a in range(n) for b in range(n))/2 for x in X]
    E = P
    for c in range(n):
        E = E - Pi[c].diff(X[c]) - Pi[c]*dlog[c]
    return E.applyfunc(simp), gam

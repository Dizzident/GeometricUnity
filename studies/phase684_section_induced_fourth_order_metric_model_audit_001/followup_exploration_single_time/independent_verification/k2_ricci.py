import sympy as sp, sys
from core import Model
l, H = sp.symbols('l H', positive=True)
for n in (2, 3, 4):
    m = Model(n, l, H)
    Ric = m.ricci()
    off = [Ric[a, b] for a in range(m.dim) for b in range(m.dim) if a != b and Ric[a, b] != 0]
    print(f"n={n} dim={m.dim} offdiag nonzero:", len(off))
    R = sum(m.eta[a] * Ric[a, a] for a in range(m.dim)); R = sp.simplify(R)
    print("  div E_a (nonzero):", {m.labels[a]: m.div[a] for a in range(m.dim) if m.div[a] != 0})
    seen = {}
    for a in range(m.dim):
        ric_mixed = sp.simplify(m.eta[a] * Ric[a, a])            # Ric^a_a eigenvalue
        ein = sp.simplify(ric_mixed - R / 2)
        seen.setdefault(m.labels[a][0], set()).add((ric_mixed, ein))
    print("  scalar curvature R =", R)
    for k, v in seen.items(): print("  leg", k, " (Ric^a_a, Einstein^a_a):", v)
    if n == 4:
        lam = sp.symbols('lam')
        # H^2 L = 1/(16(4lam-1)); at lam=1/2: H^2 = 1/(16 l^2)
        for k, v in seen.items():
            print("   lam=1/2:", k, [(sp.simplify(x.subs(H, 1/(4*l))), sp.simplify(y.subs(H, 1/(4*l)))) for x, y in v])

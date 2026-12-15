# Q1: leg values of the frozen link over a constant-curvature base on the conformal slice.  EXACT (sympy rationals).
# Inputs taken from the records (inherited, not re-derived here): phase678 item 2 (Einstein eigenvalues on the slice;
# re-derived independently in float by t1_geom.py from a Nomizu-type frame) and phase673 E1 (mu_j = sum t - 2 t_j,
# reproduced in float by t2_ferm.py on the 1920-dimensional frozen symbol).
import sympy as sp
u, lam, L, K, s = sp.symbols('u lam L K s')
a = 3*(15*lam - 4)/(2*(4*lam - 1)); b = 5*(7*lam - 2)/(2*(4*lam - 1))
GH, Gtr, G9 = a - 3*u, a - 6*u, b - 6*u          # times 1/L ;  u = K L / s
tot = 4*GH + Gtr + 9*G9
mu = {'H': sp.simplify(tot - 2*GH), 'tr': sp.simplify(tot - 2*Gtr), '9': sp.simplify(tot - 2*G9)}
print("general fibre parameter: (units n_E/(kappa L))")
for k, v in mu.items():
    print(f"  mu_{k} =", sp.factor(sp.together(v)), "   zero at u =", sp.simplify(sp.solve(v, u)[0]))
print("lam = 1/2:")
for k, v in mu.items():
    v2 = sp.expand(v.subs(lam, sp.Rational(1, 2)))
    print(f"  mu_{k} = {v2}   zero at u = {sp.solve(v2, u)[0]}   rho^2/L = {1/sp.solve(v2, u)[0]}")
print("  flat limit u -> 0:", [sp.expand(v.subs(lam, sp.Rational(1, 2))).subs(u, 0) for v in mu.values()], " ratio 33:35")
print("  ratio mu_H : mu_9 =", sp.factor(sp.simplify((mu['H']/mu['9']).subs(lam, sp.Rational(1, 2)))))
# chirally projected member: W(P) = sum_j (sum_{a != j} tau_a^2) eta_j P_j^2 with tau = 4 G (phase673 D5: exact on samples)
tH, ttr, t9 = [4*x.subs(lam, sp.Rational(1, 2)) for x in (GH, Gtr, G9)]
wH = sp.expand(3*tH**2 + ttr**2 + 9*t9**2); wtr = sp.expand(4*tH**2 + 9*t9**2); w9 = sp.expand(4*tH**2 + ttr**2 + 8*t9**2)
print("chirally projected member, coefficients of the moved factor (P.P)^2 + 4 m^2 W(P):")
for nm, w in [('H', wH), ('tr', wtr), ('9', w9)]:
    print(f"  w_{nm} = {w}  discriminant {sp.discriminant(w, u)}  value at u=0: {w.subs(u,0)}  minimum {sp.nsimplify(w.subs(u, sp.solve(sp.diff(w,u),u)[0]))} at u = {sp.solve(sp.diff(w,u),u)[0]}")
print("  (negative discriminants: the coefficients are sums of squares that never vanish together since G_H - G_tr = 3u)")
print("sign of u = K L / s, with K defined by R^r_smn = K (d^r_m g_sn - d^r_n g_sm) against the base metric as signed:")
print("  the quadric eta(x,x) + w^2/K = 1/K carries the chart-2 metric eta + K x x^T/(1 - K x.x); ambient form eta (+) sign(K)")
for eta4, sL, tot_ in [("(+,-,-,-)", "+", "(7,7)"), ("(-,+,+,+)", "+", "(9,5)"), ("(+,+,+,+)", "+", "(13,1)")]:
    for sK in ["+", "-"]:
        amb = eta4[:-1] + "," + sK + ")"
        p = amb.count("+"); q = amb.count("-")
        usign = "+" if sK == sL else "-"
        print(f"  total {tot_}: base {eta4}, L>0, K{'>' if sK=='+' else '<'}0: ambient signature ({p},{q}) -> isometry algebra so({p},{q}); u {'>' if usign=='+' else '<'} 0; zeros of mu {'EXIST' if usign=='+' else 'do not exist'}")

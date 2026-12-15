# Q3: the link legs off the conformal slice, from phase678 item 3 (closed-form Ricci tensor at the fibre point diag(d_i),
# x_i = eta_i/d_i; INHERITED, proved there) and mu_j = sum_a t_a - 2 t_j with t_a = eps G_a (phase673 E1).  EXACT (sympy).
# Units L = 1, lam = 1/2 (W = 1, C = -10); d_i = s eta_i exp(h_i), sum h_i = 0, u = K/s, so K x_i = u exp(-h_i).
import sympy as sp
u = sp.symbols('u'); h = sp.symbols('h1:5'); t = sp.symbols('t')
X = [u*sp.exp(-hi) for hi in h]
RicH = [sp.Rational(1, 4) + 3*X[i] - sum((X[i]-X[j])**2 for j in range(4) if j != i) for i in range(4)]
Ricf = {(i, j): -sp.Rational(5, 4) + (X[i]-X[j])**2 for i in range(4) for j in range(i+1, 4)}
R = -10 + 3*sum(X) - (4*sum(x**2 for x in X) - sum(X)**2)
# consistency: R = sum of all Ricci eigenvalues
tot = sum(RicH) + sum(Ricf.values()) + 3*(-sp.Rational(5, 4)) + sp.Rational(1, 4)
print("trace check R - sum Ric =", sp.simplify(tot - R))
# sum_a G_a = R - 7 R = -6 R ; mu_j = -6R - 2(Ric_j - R/2) = -5R - 2 Ric_j
muH = [sp.expand(-5*R - 2*r) for r in RicH]; muf = {k: sp.expand(-5*R - 2*r) for k, r in Ricf.items()}
mud = sp.expand(-5*R + sp.Rational(5, 2)); mutr = sp.expand(-5*R - sp.Rational(1, 2))
def ser(e, order=2):
    e = e.subs({hi: t*hi for hi in h}); e = sp.series(e, t, 0, order+1).removeO()
    e = sp.expand(e.subs(t, 1)); return e
sub4 = {h[3]: -h[0]-h[1]-h[2]}
print("on the slice (h = 0): mu_H, mu_tr, mu_9 =", muH[0].subs({hi: 0 for hi in h}), mutr.subs({hi: 0 for hi in h}), mud.subs({hi: 0 for hi in h}))
S2 = sum(hi**2 for hi in h)
print("second-order expansions around the slice (traceless diagonal deviations, S2 = sum h_i^2 = tr h^2):")
e = ser(R); print("  R        =", sp.collect(sp.expand(e.subs(sub4)), u), "\n     check R - [-10 + 12u + u(3/2 - 4u) S2] =", sp.simplify(sp.expand((e - (-10 + 12*u + u*(sp.Rational(3, 2) - 4*u)*S2)).subs(sub4))))
e = ser(mutr); print("  mu_tr - [99/2 - 60u - 5u(3/2 - 4u) S2] =", sp.simplify(sp.expand((e - (sp.Rational(99, 2) - 60*u - 5*u*(sp.Rational(3, 2) - 4*u)*S2)).subs(sub4))))
e = ser(mud); print("  mu_diag - [105/2 - 60u - 5u(3/2 - 4u) S2] =", sp.simplify(sp.expand((e - (sp.Rational(105, 2) - 60*u - 5*u*(sp.Rational(3, 2) - 4*u)*S2)).subs(sub4))))
for i in range(4):
    e = ser(muH[i])
    guess = sp.Rational(99, 2) - 66*u + 6*u*h[i] - 5*u*(sp.Rational(3, 2) - 4*u)*S2 - 3*u*h[i]**2 + 2*u**2*(4*h[i]**2 + S2)
    print(f"  mu_H,{i+1} - [99/2 - 66u + 6u h_i - 3u h_i^2 + 2u^2(4 h_i^2 + S2) - 5u(3/2-4u) S2] =", sp.simplify(sp.expand((e - guess).subs(sub4))))
e = ser(muf[(0, 1)]); print("  mu_(12) - [105/2 - 60u - 5u(3/2-4u) S2 - 2u^2 (h_1-h_2)^2] =", sp.simplify(sp.expand((e - (sp.Rational(105, 2) - 60*u - 5*u*(sp.Rational(3, 2) - 4*u)*S2 - 2*u**2*(h[0]-h[1])**2)).subs(sub4))))
print("FIRST-ORDER SPLITTING: mu_H as a matrix on the four horizontal legs = (99/2 - 66u) 1 + 6u h + O(h^2); at u = 3/4 the coefficient is 9/2.")
print("values of the Hessian coefficient -5u(3/2 - 4u) of tr h^2 in the scalar-type legs: at u = 3/4:", -5*sp.Rational(3,4)*(sp.Rational(3,2)-3), " at u = 33/40:", -5*sp.Rational(33,40)*(sp.Rational(3,2)-sp.Rational(33,10)), " at u = 7/8:", -5*sp.Rational(7,8)*(sp.Rational(3,2)-sp.Rational(7,2)))
print("signature of tr h^2 on the nine traceless eta-symmetric directions (= sign pattern of the fibre metric there):")
import numpy as np
for eta in [(1, -1, -1, -1), (1, 1, 1, 1), (-1, 1, 1, 1)]:
    pos = 3 + sum(1 for i in range(4) for j in range(i+1, 4) if eta[i]*eta[j] > 0); neg = 6 - (pos - 3)
    print(f"  base {eta}: ({pos},{neg})")
# exact zero locus of the horizontal legs along a one-parameter shape family h = y*(1,1,1,-3)... keep exact:
y = sp.symbols('y')
fam = {h[0]: y, h[1]: y, h[2]: y, h[3]: -3*y}
m1 = sp.simplify(muH[0].subs(fam)); m4 = sp.simplify(muH[3].subs(fam))
print("family h = y(1,1,1,-3): mu_H on legs 1-3:", sp.factor(sp.expand(m1.rewrite(sp.exp))), "\n   on leg 4:", sp.factor(sp.expand(m4.rewrite(sp.exp))))
for yy in [sp.Rational(-1, 5), 0, sp.Rational(1, 5)]:
    r1 = [sp.N(r, 8) for r in sp.solve(sp.expand(m1.subs(y, yy)), u)]; r4 = [sp.N(r, 8) for r in sp.solve(sp.expand(m4.subs(y, yy)), u)]
    print(f"   y={yy}: zeros in u of legs 1-3: {r1}; of leg 4: {r4}")

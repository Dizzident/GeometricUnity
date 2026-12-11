#!/usr/bin/env python3
"""x673 S1: background data of the chiral solution T_pm = -(1/kappa) O_pm(F_B), exact rationals (x672 core).  usage: s1_background.py num den"""
import sys, math, time
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672')
from fractions import Fraction as Fr
import core
from core import Cl, of_add, of_scale, tw_add
lam = Fr(int(sys.argv[1]), int(sys.argv[2])) if len(sys.argv) > 2 else Fr(1, 2)
tag = '%d_%d' % (lam.numerator, lam.denominator)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
G = core.Geom(lam); cl = Cl(G); g = G.g
P('=== x673 S1 background, lambda =', lam, ' Gram', g, ' signature (+,-) =', (sum(1 for x in g if x > 0), sum(1 for x in g if x < 0)))
Om = cl.volume(); Om2 = cl.mul(Om, Om)
P('Omega^2 =', Om2, '; Omega anticommutes with every G_a:', all(not cl.acomm(Om, cl.gam(a)) for a in range(14)))
w2 = Om2[0]
rt = Fr(math.isqrt(w2.numerator), math.isqrt(w2.denominator)) if w2 > 0 else None
if rt is None or rt * rt != w2:
    P('Omega^2 is not a positive rational square at this lambda: Om^ not rational in this frame; stop.'); open('out_s1_%s.txt' % tag, 'w').write('\n'.join(out) + '\n'); sys.exit()
Omh = Cl.scale(Om, 1 / rt)
P('Om^ = Omega/%s, Om^^2 = %s' % (rt, cl.mul(Omh, Omh)))
def charge_parts(X):
    ev = {k: v for k, v in X.items() if bin(k).count('1') % 2 == 0}
    od = {k: v for k, v in X.items() if bin(k).count('1') % 2 == 1}
    oX = cl.mul(Omh, od)
    return Cl.scale(Cl.add(od, oX), Fr(1, 2)), ev, Cl.scale(Cl.add(od, oX, -1), Fr(1, 2))     # (+1, 0, -1)
Bf = cl.Bform(); FB = cl.curv(Bf)
P('F_B: %d nonzero components; all of Clifford degree 2: %s ; span rank not recomputed (x672: 16)' % (len(FB), all(bin(k).count('1') == 2 for W in FB.values() for k in W)))
cA = cl.E3(FB); cO = cl.E3(FB, pre=Om)
names = [''.join(str(x) for x in nm) for nm in G.names[:14]]
P('E3A(F_B)_j = coefficient x G_j :', [(names[j], str(cA[j].get(1 << j, 0))) for j in range(14)], ' pure degree one, only G_j:', all(set(cA[j]) <= {1 << j} for j in range(14)))
for s in (1, -1):
    c = of_add(cA, of_scale(cO, Fr(s) / rt))          # c = O_s(F_B);  T_s = -(1/kappa) c
    sg = '+' if s > 0 else '-'
    P('--- member (1 %s Om^) E3A' % sg)
    degs = sorted(set(bin(k).count('1') for X in c for k in X))
    P('  O(F_B): Clifford degrees present %s ; equals (1 %s Om^) E3A(F_B) componentwise: %s' % (degs, sg, all(c[j] == Cl.add(cA[j], cl.mul(Omh, cA[j]), s) for j in range(14))))
    ch = [charge_parts(X) for X in c]
    P('  charge content of O(F_B): pure charge %+d: %s' % (s, all((not p[1]) and (not p[2 if s > 0 else 0]) for p in ch)))
    # mechanism checks
    dc = cl.dB(c, Bf)
    P('  d_B O(F_B): %d nonzero components (so d_B T != 0: %s); O(d_B c) = 0: %s ; every [c_a,c_b] = 0: %s ; every product c_a c_b = 0: %s' % (
        len(dc), len(dc) > 0, all(not X for X in cl.E3(dc, pre=None) ) if False else all(not X for X in of_add(cl.E3(dc), of_scale(cl.E3(dc, pre=Om), Fr(s) / rt))),
        all(not v for v in cl.wedge(c).values()), all(not cl.mul(c[a], c[b]) for a in range(14) for b in range(14))))
    if dc:
        dd = sorted(set(bin(k).count('1') for X in dc.values() for k in X))
        chd = all((not charge_parts(X)[1]) and (not charge_parts(X)[2 if s > 0 else 0]) for X in dc.values())
        P('     d_B c: Clifford degrees %s ; pure charge %+d: %s ; components by leg type (h=horizontal,t=trace,f=traceless fibre): %s' % (dd, s, chd,
          sorted(set((('h' if a < 4 else 't' if a == 13 else 'f') + ('h' if b < 4 else 't' if b == 13 else 'f')) for (a, b) in dc))))
        ex = sorted(dc.items())[0]
        P('     example: (d_B c)_{%s,%s} = %s' % (names[ex[0][0]], names[ex[0][1]], {bin(k)[2:]: str(v) for k, v in list(ex[1].items())[:4]}))
    # exact solution at two kappas via the full Wang curvature
    for kap in (Fr(3, 7), Fr(-5), Fr(100)):
        T = of_scale(c, -1 / kap)
        FA = cl.curv(of_add(Bf, T))
        U = of_add(of_add(cl.E3(FA), of_scale(cl.E3(FA, pre=Om), Fr(s) / rt)), of_scale(T, kap))
        diff = tw_add(tw_add(FA, FB, -1), cl.dB(T, Bf), -1)
        P('  kappa = %s: Upsilon(T) = 0 exactly: %s ; F_{B+T} - F_B - d_B T = 0: %s ; <T,T> = %s ; <T,O(F_B)> = %s ; action density S(T) = %s' % (
            kap, all(not X for X in U), len(diff) == 0, cl.pair(T, T), cl.pair(T, c), cl.pair(T, c) + kap / 2 * cl.pair(T, T)))
    # stabiliser in so(7,7): X = E_cd generators (g-antisymmetric), (X.T)_f = [sigma(X),T_f] - sum_b X^b_f T_b
    E = hom_E = None
    import hom
    Ech = hom.Echelon(); gens = []
    keys = sorted(set((f, k) for f in range(14) for k in range(1 << 14) if False))
    rows = []
    for a in range(14):
        for b in range(a + 1, 14):
            X = [[Fr(0)] * 14 for _ in range(14)]
            X[a][b] = Fr(1); X[b][a] = -Fr(g[a], g[b])          # g_a X^a_b + g_b X^b_a = 0
            sX = cl.sigma(X)
            img = []
            for f in range(14):
                Y = cl.comm(sX, c[f]) if c[f] else {}
                for bb in range(14):
                    if X[bb][f] != 0 and c[bb]: Y = Cl.add(Y, c[bb], -X[bb][f])
                img.append(Y)
            rows.append(img)
    allk = sorted(set((f, k) for img in rows for f in range(14) for k in img[f]))
    idx = {kk: i for i, kk in enumerate(allk)}
    for img in rows:
        v = [Fr(0)] * len(allk)
        for f in range(14):
            for k, val in img[f].items(): v[idx[(f, k)]] = val
        Ech.add(v)
    P('  stabiliser of T in so(7,7): dim = 91 - rank = %d   (so(1,3) isotropy: 6; so(1,4)+so(6,3) would be 46)' % (91 - Ech.dim()))
    # isotropy invariance
    P('  T is so(1,3)-equivariant (Aff(4)-invariant): %s' % all(all(not X for X in cl.Hact(k, c)) for k in range(6)))
P('done %.1fs' % (time.time() - t0))
open('out_s1_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')

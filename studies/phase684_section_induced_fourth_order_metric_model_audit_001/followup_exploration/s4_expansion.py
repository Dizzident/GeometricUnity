# s4: second-order expansion of the induced volume about a constant section eta (flat Y), exact at random rational data.
# claim: sqrt|det s^*G| / sqrt|det eta| = 1 + (1/2) tr e + (1/8)(tr e)^2 - (1/4) tr(e^2)
#          + (L/2) eta^ab [ tr(d_a e d_b e) - lam tr(d_a e) tr(d_b e) ] + O(3),  e = eta^-1 h  (h = g - eta, value and gradient independent)
# also signature bookkeeping: total signature of G, induced, normal, for the critical sections found.
import sympy as sp, random
L, lam, ep = sp.symbols('L lam epsilon')
rnd = random.Random(687)
rq = lambda: sp.Rational(rnd.randint(-5, 5), rnd.randint(1, 4))
for sig in ((1,1,1,1), (-1,1,1,1), (1,-1,-1,-1)):
    eta = sp.diag(*sig); ei = eta.inv()
    def sym(): 
        M = sp.zeros(4,4)
        for i in range(4):
            for j in range(i,4): M[i,j] = M[j,i] = rq()
        return M
    h = sym(); dh = [sym() for _ in range(4)]
    g = eta + ep*h; gi_series = ei - ep*ei*h*ei + ep**2*ei*h*ei*h*ei        # enough for O(ep^2): derivative terms are already O(ep^2)
    Ma = [ei*(ep*d) for d in dh]                                            # g^-1 d_a g to the order needed
    gam = sp.zeros(4,4)
    for a_ in range(4):
        for b_ in range(4):
            gam[a_,b_] = g[a_,b_] + L*((Ma[a_]*Ma[b_]).trace() - lam*Ma[a_].trace()*Ma[b_].trace())
    ratio = sp.expand(gam.det()/eta.det())
    ser = sp.series(sp.sqrt(ratio), ep, 0, 3).removeO()
    e = ei*h; de = [ei*d for d in dh]
    kin = sum(ei[a_,b_]*((de[a_]*de[b_]).trace() - lam*de[a_].trace()*de[b_].trace()) for a_ in range(4) for b_ in range(4))
    claim = 1 + ep*e.trace()/2 + ep**2*(e.trace()**2/8 - (e*e).trace()/4 + L*kin/2)
    print('signature', sig, ' expansion identity holds:', sp.expand(ser - claim) == 0)
# fibre-metric signature at lam = 1/2 for each base signature (per unit L > 0)
import numpy as np
def fib_sig(sig, lv=0.5):
    eta = np.diag(sig).astype(float); ei = np.linalg.inv(eta)
    pairs = [(i,j) for i in range(4) for j in range(i,4)]
    def bas(i,j):
        M = np.zeros((4,4)); M[i,j] = M[j,i] = 1; return M
    B = [bas(*p) for p in pairs]
    Q = np.array([[np.trace(ei@x@ei@y) - lv*np.trace(ei@x)*np.trace(ei@y) for y in B] for x in B])
    w = np.linalg.eigvalsh(Q); return int((w > 0).sum()), int((w < 0).sum())
for sig in ((1,1,1,1), (-1,1,1,1), (1,-1,-1,-1)):
    p, q = fib_sig(sig); bp = sum(1 for s_ in sig if s_ > 0); bq = 4 - bp
    print('base', sig, ' fibre form signature (lam=1/2, per L>0):', (p, q), ' total L>0:', (bp+p, bq+q), ' total L<0:', (bp+q, bq+p),
          ' normal bundle if induced is (3,1) [L>0 / L<0]:', (bp+p-3, bq+q-1), (bp+q-3, bq+p-1), ' if induced (1,3):', (bp+p-1, bq+q-3), (bp+q-1, bq+p-3))

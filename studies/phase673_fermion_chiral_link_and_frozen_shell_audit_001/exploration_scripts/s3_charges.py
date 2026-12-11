"""x674 s3 (part D): charge selection rules of O_s = (1+s Om) E3A on End(S)-valued two-forms, exact integers, random inputs;
charges of the fermion bilinear sources.  O_s(w)_j = - sum_{a<b} eta_a eta_b ( (1+sOm) g_jab w_ab + w_ab (1+sOm) g_jab )."""
import sys, numpy as np, lib
from lib import *
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
rng = np.random.default_rng(674)
def proj(X, c):
    """charge projection (times 2): charge 0 = even part (commutes with Om); charge +-1 = odd part with Om X = +-X"""
    if c == 0: return X + OM @ X @ OM                # 2 * even part (Om^2 = 1; even commutes)
    odd2 = X - OM @ X @ OM                            # 2 * odd part
    return odd2 + c * (OM @ odd2)                     # 4 * charge-c part ... scale irrelevant for zero tests
def Os(w, s, j):
    acc = np.zeros((NS, NS), dtype=np.int64)
    for (a, b), X in w.items():
        if j in (a, b): continue
        K = (I128 + s * OM) @ g3(j, a, b)
        acc -= ETA[a] * ETA[b] * (K @ X + X @ K)
    return acc
pairs = [(0, 1), (0, 7), (2, 9), (4, 5), (5, 12), (3, 13), (8, 10), (6, 11)]
ok = {}
for s in (1, -1):
    for cin in (1, 0, -1):
        w = {ab: proj(rng.integers(-3, 4, size=(NS, NS)), cin) for ab in pairs}
        res = {}
        for j in (0, 3, 6, 9, 13):
            o = Os(w, s, j)
            for cout in (1, 0, -1): res[cout] = res.get(cout, False) or bool(proj(o, cout).any())
        ok[(s, cin)] = res
        P('[exact, random integer two-forms on %d component pairs] s=%+d, input charge %+d -> output charges present: %s' % (len(pairs), s, cin, [c for c in (1, 0, -1) if res[c]]))
P('rule: O_s maps charge -s -> 0, 0 -> s, s -> nothing:', all(ok[(s, -s)] == {1: False, 0: True, -1: False} and [c for c in (1, 0, -1) if ok[(s, 0)][c]] == [s] and not any(ok[(s, s)].values()) for s in (1, -1)))
# products: charge(XY) = charge X + charge Y, vanishing if |sum| = 2
X = {c: proj(rng.integers(-3, 4, size=(NS, NS)), c) for c in (1, 0, -1)}
tab = {}
for c1 in (1, 0, -1):
    for c2 in (1, 0, -1):
        Z = X[c1] @ X[c2]
        tab[(c1, c2)] = [c for c in (1, 0, -1) if proj(Z, c).any()]
P('[exact] charges present in a product X_c1 X_c2:', tab)
# rank-one bilinears |psi><chibar| : charge of P_a psi (x) chibar P_b
psi = rng.integers(-3, 4, size=(NS, 1)); chi = rng.integers(-3, 4, size=(1, NS))
for a in (1, -1):
    for b in (1, -1):
        Jm = ((I128 + a * OM) @ psi) @ (chi @ (I128 + b * OM))
        P('[exact] bilinear |psi_%+d><chibar restricted to S_%+d| has charges: %s' % (a, b, [c for c in (1, 0, -1) if proj(Jm, c).any()]))
# pairing: tr(X_c Y_c') nonzero only for c + c' = 0
tr = {(c1, c2): int(np.trace(X[c1] @ X[c2])) != 0 for c1 in (1, 0, -1) for c2 in (1, 0, -1)}
P('[exact] trace pairing tr(X_c Y_c\') non-zero (random) only for c+c\'=0:', tr)
open('out_s3_charges.txt', 'w').write('\n'.join(out) + '\n')

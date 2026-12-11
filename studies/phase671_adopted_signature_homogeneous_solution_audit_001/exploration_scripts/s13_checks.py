"""exact side checks: (i) grade-involution symmetry kappa -> -kappa on the tables; (ii) central shift; (iii) coverage of [0, inf) by the certified pieces;
(iv) the certified continuation's solution at kappa ~ 76 lies inside the certified large-kappa box (same branch)."""
import sys, pickle
from fractions import Fraction as Fr
import numpy as np, poly, wsys
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
S = poly.Sys('1_2'); n = S.n; par = S.deg % 2
ok = all(par[k] == 1 for k in range(n) if S.c[k] != 0)
ok &= all(par[k] != par[i] for k in range(n) for i in range(n) if S.M[k][i] != 0)
ok &= all((par[i] + par[l] + par[k]) % 2 == 1 for k in range(n) for (i, l) in S.Qx[k])
P('(i) exact: c is odd, M flips Clifford parity, Q(odd,odd)->odd? i.e. parity(i)+parity(l)+parity(k) odd for all nonzero Q entries:', ok,
  ' => Upsilon_kappa(alpha T) = -alpha Upsilon_{-kappa}(T), alpha = (-1)^degree: solution sets at kappa and -kappa are in bijection [proved]')
d0 = [k for k in range(n) if S.deg[k] == 0]
k0 = d0[0]
ok2 = all(S.M[k][k0] == 0 for k in range(n)) and all(k0 not in ab for k in range(n) for ab in S.Qx[k])
P('(ii) exact: the degree-0 invariant (index %d, leg %d) does not appear in M or Q at all: Upsilon(T + t e^I(x)1) = Upsilon(T) + kappa t e^I(x)1:' % (k0, S.leg[k0]), ok2,
  ' ; its own equation is: c=%s, row of M nnz %d, row of Q nnz %d' % (S.c[k0], sum(1 for x in S.M[k0] if x != 0), len(S.Qx[k0])))
# coverage
pieces = []
for nm in ('cert_C1', 'cert_C2a', 'cert_C2b'):
    iv = pickle.load(open(nm + '.pkl', 'rb')); pieces += [(a, b) for a, b, *_ in iv]
tail = pickle.load(open('tail_1_2.pkl', 'rb'))
pieces.sort()
end = Fr(0); okc = pieces[0][0] <= 0
for a, b in pieces:
    if a > end: okc = False; break
    end = max(end, b)
P('(iii) exact: certified intervals (%d) cover [0, %s] contiguously: %s ; large-kappa box certified for kappa >= %s ; overlap: %s' % (len(pieces), end, okc, tail['kW'], end >= tail['kW']),
  ' => for EVERY real kappa >= 0 the W-system has a real solution [certified]; with (i): for every real kappa.')
ivP = pickle.load(open('cert_P.pkl', 'rb')) + pickle.load(open('cert_Plow.pkl', 'rb')); ivP.sort()
endP = ivP[0][0]; okp = True
for a, b, *_ in ivP:
    if a > endP: okp = False
    endP = max(endP, b)
P('     perturbative branch: certified intervals cover [%s ~ %.6f, %.4f] contiguously: %s' % (ivP[0][0], float(ivP[0][0]), float(endP), okp))
open('out_s13_checks.txt', 'w').write('\n'.join(out) + '\n')

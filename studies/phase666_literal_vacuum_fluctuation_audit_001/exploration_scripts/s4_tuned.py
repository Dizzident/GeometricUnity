#!/usr/bin/env python3
"""x667 S4: is the exact homogeneous pencil singular (det == 0 identically in s) at the tuned couplings where the frozen
pencil has a kernel for every p?  eps=+1, theory I.  rho = 15/(2(312 - c))."""
import sys
from fractions import Fraction as Fr
import s4lib
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
S = s4lib.Sector(eps, 'I')
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S4 tuned couplings, eps=%+d: frozen vs exact homogeneous pencil' % eps)
cl_ = ['-136/3', '-128/3', '-40', '-112/3', '-104/3', '-32', '-88/3', '-80/3', '-24', '-64/3', '-56/3', '-16', '0', '16', '208'] if eps == 1 else ['544', '624', '336', '400', '1408/3']
for cs_ in cl_:
    c = Fr(cs_); rho = Fr(15, 2) / (Fr(312) - c) * eps
    assert rho > 0 and S.cval(rho) == c
    res = []
    for key in sorted(S.blocks):
        idx = S.blocks[key]
        Qf = S.charpoly(idx, rho, c, False); Qe = S.charpoly(idx, rho, c, True)
        res.append('%d%s: frozen %s, exact %s' % (key[0], 'k' if key[1] == 0 else 'p', 'SINGULAR' if Qf.is_zero else 'deg %d' % Qf.degree(), 'SINGULAR' if Qe.is_zero else 'deg %d' % Qe.degree()))
    P('  c = %-7s rho = %-10s : %s' % (cs_, rho, ' | '.join(res)))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_tuned_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')

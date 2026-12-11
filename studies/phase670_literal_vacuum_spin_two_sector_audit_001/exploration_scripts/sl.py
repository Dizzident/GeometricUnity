"""x671: sector objects for the diagonal block D_l on U_l, loaded from m3_ops npz; inherits the exact tools of x668/seclib."""
import numpy as np
from fractions import Fraction as Fr
import seclib
class Sec2(seclib.Sec):
    def __init__(self, side, eps, l, s_):
        d = np.load('/tmp/claude-1000/s/072839315055/scratchpad/x671/ops_%s_eps%d_l%d_sec%d.npz' % (side, eps, l, s_))
        self.side, self.eps, self.s, self.theory, self.l = side, eps, s_, 'I', l
        self.name = '%s eps=%+d l=%d (%s,P%s)' % (side, eps, l, 'kp'[s_ // 2], '+-'[s_ % 2])
        self.deg, self.w, self.t3, self.par, self.sg, self.ix = d['deg'], d['w'], d['t3'], d['par'], d['sg'], d['ix']
        self.n = len(self.deg); self.E = np.nonzero(self.par == 0)[0]; self.O = np.nonzero(self.par == 1)[0]
        self.G = d['G']; self.Hn = d['Hn']; self.Hd = 3
        m = d['meta']
        self.An = d['An']; self.Ad = int(m[0]); self.AIn = d['AIn']; self.AId = int(m[1]); self.Bn = d['Bn']; self.Bd = int(m[2])
        self.Csn = d['Csn']; self.Csd = Fr(int(m[3]), int(m[4])); self.al_nu, self.al_I = Fr(4), Fr(-2)

"""x675 s8: [mod p] the T-side operator on values (ray along e_0, stabiliser so(3)) against the S-side rational blocks:
   det_V( s A_nu^T + i om B^T + sig A_I + K0^T + m M ) = prod_j X_j(s, y)^(2j+1) with y^2 = xi = +om^2,
   X_j(s,y) = det_{U_j}( s A_nu + y B + sig A_I + K0 + m M ) computed on the side-S blocks.   p = 2147483629 (has sqrt(-1))."""
import sys, time, pickle
from fractions import Fraction as Fr
import numpy as np
from core import *
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x673')
from geo import det_modp
t0 = time.time()
p = 2147483629
i_ = pow(2, (p - 1) // 4, p); assert i_ * i_ % p == p - 1
geo = Geom(); sp = Spin(1); op = Ops(geo, sp, 0)
blocks = pickle.load(open('blocks_S.pkl', 'rb'))['blocks']
def fmod(q): q = Fr(q); return int(q.numerator) % p * pow(int(q.denominator) % p, p - 2, p) % p
print('side T: g^-1(nu,nu) =', sum(ETAF[a] * op.nu[a] ** 2 for a in range(14)))
for (s0, om0, sg0, mkey, mval) in ((3, 5, 0, None, 0), (11, 7, 2, 'M4_s+1_e+1', Fr(1, 8)), (4, 9, 1, 'M4_s-1_e-1', Fr(3, 4)), (6, 5, 0, 'M4_plain_e+1', Fr(1, 400))):
    Mx = np.zeros((NV, NV), dtype=np.int64)
    terms = [(Fr(s0), op.A_nu), (Fr(sg0), op.A_I), (Fr(1), op.K0)]
    for c, X in terms:
        Mx = (Mx + fmod(c / X[1]) * (X[0] % p)) % p
    Mx = (Mx + (i_ * om0 % p) * (op.B[0] % p)) % p
    if mkey:
        if 'plain' in mkey: M4 = Mop(sp, T_plain4(sp), 1)
        else:
            s = 1 if 's+1' in mkey else -1; e = 1 if 'e+1' in mkey else -1
            M4 = Mop(sp, T_chiral4(sp, s), e)
        Mx = (Mx + fmod(mval) * (M4 % p)) % p
    dT = det_modp(Mx, p)
    res = {}
    for ysign in (1, -1):
        prod = 1
        for j, b in blocks.items():
            n = b['dim']
            Bj = np.zeros((n, n), dtype=np.int64)
            cf = {'A_nu': Fr(s0), 'A_I': Fr(sg0), 'K0': Fr(1), 'B': Fr(ysign * om0)}
            if mkey: cf[mkey] = mval
            for nm, c in cf.items():
                Bj = (Bj + fmod(c) * np.array([[fmod(x) for x in row] for row in b[nm]], dtype=np.int64)) % p
            prod = prod * pow(det_modp(Bj, p), int(2 * j + 1), p) % p
        res[ysign] = prod
    print('[mod p] (s, om, sig) = (%d, %d, %d), M: %s x %s :  det_V(T side) == prod_j X_j^S(s, y=+om)^(2j+1): %s ; with y=-om: %s ; nonzero: %s   [%.0f s]'
          % (s0, om0, sg0, mkey, mval, dT == res[1], dT == res[-1], dT != 0, time.time() - t0), flush=True)

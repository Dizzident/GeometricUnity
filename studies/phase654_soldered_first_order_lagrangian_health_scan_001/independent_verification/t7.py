from pencil import *
from t2 import rot_generator
from t5 import detail
a = [Fr(1), Fr(0), Fr(0), Fr(1)]; b = [Fr(1, 4), Fr(0), Fr(0), Fr(-1, 4)]
for s in (1, -1):
    A = Alg(s)
    B = build(A, lambda F: op_E3(A, F, 'A'), [1, 2])
    P = pencil_coeffs(B, a, b)
    L = rot_generator(A, B['labels'], True, s)
    print('T=0 background, E3A, degrees 1+2, s=%d (w = xi^2 in mostly-minus sense; timelike iff w>0)' % s)
    for w0 in (Fr(0), Fr(-s), Fr(-s, 2)):
        detail(P, L, 40, B['labels'], A, a, w0=w0)

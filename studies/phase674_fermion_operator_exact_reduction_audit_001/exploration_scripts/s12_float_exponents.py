"""x675 s12 [float, labelled]: exponents z~ = s~^2 of the chiral member on the j = 1/2 block for several kappa, compared with the frozen
principal-part value -8226/kappa^2 (= -131616 t^2); and the kappa-independent part."""
import pickle, numpy as np
from fractions import Fraction as Fr
b = pickle.load(open('blocks_S.pkl', 'rb'))['blocks'][Fr(1, 2)]
f = lambda X: np.array([[float(x) for x in r] for r in X])
A = f(b['A_nu']); K = f(b['K0']) - 2 * A + f(b['A_I']); M4 = f(b['M4_s+1_e+1'])
z0 = np.linalg.eigvals(-np.linalg.solve(A, K)) ** 2
for kap in (0.0625, 0.25, 1.0, 4.0, 16.0, 100.0):
    z = np.linalg.eigvals(-np.linalg.solve(A, K + M4 / (4 * kap))) ** 2
    big = z[np.abs(z) > 0.2 * 8226 / kap ** 2] if kap <= 4 else np.array([])
    print('[float] kappa = %g: frozen value -8226/kappa^2 = %.6g ; exponents z~ with |z~| > 0.2 x that: %d of 104 ; z~ kappa^2/8226 = %s'
          % (kap, -8226 / kap ** 2, len(big), sorted(set((round(float(x.real * kap ** 2 / 8226), 4), round(abs(float(x.imag * kap ** 2 / 8226)), 4)) for x in big))))

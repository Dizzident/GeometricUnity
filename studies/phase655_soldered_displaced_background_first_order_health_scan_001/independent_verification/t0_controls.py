"""Controls through the same residue routine. Convention: signature (+,-,-,-), d -> i xi, action = 1/2 v^dagger P(xi) v,
a healthy scalar 1/2 (dphi)^2 - 1/2 m^2 phi^2 has P = u - m^2, residue +1."""
from health import *
import time
m2 = Fr(3)
sc = lambda u: np.array([[Fr(u) - m2]], dtype=object)
L = shell_local(sc, m2, 0); print('scalar: residue inertia', L['residue'])
def maxwell(u):
    xi = line(u); xiu = [eta[a] * xi[a] for a in range(4)]
    return np.array([[-Fr(u) * (eta[a] if a == b else 0) + xiu[a] * xiu[b] for b in range(4)] for a in range(4)], dtype=object)
L = shell_local(maxwell, 0, 1); print('Maxwell -1/4 F^2: kernel', L['kernel'], 'residue', L['residue'], 'chains', L['chains'])
for sign in (1, -1):
    gr = lambda u: quad(EE, line(u)) * sign
    print(f'{sign:+d} * (sqrt g R)_2 :  offshell kernel', 10 - la.rank(gr(Fr(7, 3))), end=' ')
    L = shell_local(gr, 0, 4); print('null-cone kernel', L['kernel'], 'residue', L['residue'], 'chains', L['chains'])
    # TT check: h_12 direction
    v = np.array([Fr(int(HIDX[k] == (1, 2))) for k in range(10)], dtype=object)
    P1 = (gr(Fr(1)) - gr(Fr(-1))) / 2
    print('      d/du of quadratic form on h_12 (TT):', v @ P1 @ v, ' P(0) h_12 = 0:', all(x == 0 for x in gr(Fr(0)) @ v))
# E symmetric and gauge invariant
E = quad(EE, [Fr(2), Fr(1, 3), Fr(-5), Fr(7, 2)]); print('E symmetric:', (E == E.T).all())
# massive Fierz-Pauli sanity is not needed. timing
import random
random.seed(1)
m = [Fr(random.randint(-9, 9), random.randint(1, 5)) for _ in range(NOPS)]
t = time.time(); M = Member(m); print('member build', time.time() - t)
s = 1; c = M.kappa / (16 * (M.a + s * M.b))
Pf = lambda u: M.pencil(line(u), c, s * c)
t = time.time(); P = Pf(Fr(5)); print('pencil build', time.time() - t)
t = time.time(); d = int_det(P[np.ix_(KEEP, KEEP)]); print('det70', time.time() - t)
t = time.time(); r = la.rank(P); print('rank', r, time.time() - t)
t = time.time(); i = la.inertia(P); print('inertia', i, time.time() - t)

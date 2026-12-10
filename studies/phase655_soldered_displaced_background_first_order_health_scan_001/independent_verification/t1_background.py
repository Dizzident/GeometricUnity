"""Task 1+2: background claims (A), (B)."""
import random, numpy as np
from fractions import Fraction as Fr
from model import *
import la
random.seed(655001)

print('base ops:', NOPS)
print('rank of span of base operators (as 64x96 maps):', la.rank(np.array([W[k].flatten() for k in range(NOPS)], dtype=object)))
print('a_k:', {NAMES[k]: str(a_k[k]) for k in range(NOPS) if a_k[k] != 0})
print('b_k:', {NAMES[k]: str(b_k[k]) for k in range(NOPS) if b_k[k] != 0})

# <T0,O(F[R])> = (a x + b y) * R on ALL linearised Riemann tensors (symbol level): T0^T W CV = A * RS
ok = True
for k in range(NOPS):
    for (mn) in CV:
        l1 = THETA @ W[k] @ CV[mn]; l2 = OTHETA @ W[k] @ CV[mn]
        ok &= all(l1[i] == a_k[k] * RS[mn][i] for i in range(10)) and all(l2[i] == b_k[k] * RS[mn][i] for i in range(10))
print('<theta,O_k(Riem)> = a_k R and <Omega theta,O_k(Riem)> = b_k R on all linearised Riemann tensors, every base op:', ok)

def rnd(): return Fr(random.randint(-9, 9), random.randint(1, 5))
def rand_member(nz=None):
    m = [rnd() for _ in range(NOPS)]
    return m

named = {
 'E3A': {'first[G;C]': 1, 'second[G,C;G2,C]': -1, 'second[G,A;G2,A]': 1},
 'first[G;C] only': {'first[G;C]': 1},
 'mixed plain+Omega': {'first[G;C]': 2, 'first[OG;C]': Fr(1, 3), 'second[G,A;G2,A]': -1, 'second[OG,C;iOG2,A]': Fr(5, 7), 'second[G,C;iOG2,A]': Fr(1, 2), 'first[OG;A]': 3},
}
members = {n: [Fr(d.get(NAMES[k], 0)) for k in range(NOPS)] for n, d in named.items()}
for i in range(4): members[f'random{i}'] = rand_member()

for name, m in members.items():
    for kappa in (Fr(1), Fr(-3, 2)):
        M = Member(m, kappa)
        a, b = M.a, M.b
        print(f'\n== {name} kappa={kappa}: a={a} b={b}')
        # reduced identities at random (x,y)
        x, y = rnd(), rnd()
        T0 = M.T0(x, y)
        V = M.potential(T0); Nn = M.norm(T0)
        print('   V == 32 (a x + b y)(x^2-y^2):', V == 32 * (a * x + b * y) * (x * x - y * y), ' <T0,T0> == 4(y^2-x^2):', Nn == 4 * (y * y - x * x))
        # contracted T equation: T0 . grad = 12 A K + 3V + kappa N
        K = rnd()
        gr = M.gradient(T0, K)
        A = a * x + b * y
        print('   T0.grad == 12AK+3V+kappa N:', T0 @ gr == 12 * A * K + 3 * V + kappa * Nn)
        # gradient lies in span{theta, Omega theta} (dual): components
        # project: grad_i = alpha G1 theta_i + beta G1 otheta_i ?
        B = np.array([G1 * THETA, G1 * OTHETA], dtype=object).T
        rk = la.rank(np.column_stack([B, gr]))
        print('   gradient in span of the two invariants (rank 2):', rk <= 2)
        # pure theta: T-eq and metric eq
        # T-eq along theta: a(12K + 96x^2) - 4 kappa x
        T1 = M.T0(x, 0); g1 = M.gradient(T1, K)
        print('   pure theta: theta.grad == a(12K+96x^2)-4 kappa x:', THETA @ g1 == a * (12 * K + 96 * x * x) - 4 * kappa * x,
              '; Otheta.grad =', OTHETA @ g1, '(= b(12K+32x^2):', OTHETA @ g1 == b * (12 * K + 32 * x * x), ')')
        # no-go: solve T eq (theta comp) for K given x, then metric eq residual 12AK+2V+kappa N = -V = -32 a x^3
        if a != 0:
            Ks = (4 * kappa * x - 96 * a * x * x) / (12 * a)
            g1 = M.gradient(T1, Ks)
            met = 12 * a * x * Ks + 2 * M.potential(T1) + kappa * M.norm(T1)
            print(f'   pure theta on its T-eq (K={Ks}): theta.grad={THETA @ g1}, metric(scaling) residual={met} (== -32 a x^3: {met == -32 * a * x ** 3}), other grad comps zero: {all(v == 0 for v in g1) }')
        for s in (1, -1):
            if a + s * b == 0:
                print(f'   s={s}: a+s b = 0, no branch'); continue
            c = kappa / (16 * (a + s * b))
            T0 = M.T0(c, s * c)
            gr = M.gradient(T0, 0)
            BT0 = np.einsum('qij,j->qi', Br, T0)
            comm = BT0 @ T0
            f = M.potential(T0) + kappa / 2 * M.norm(T0)
            print(f'   s={s}: c={c}: full T-eq 64 comps zero: {all(v == 0 for v in gr)}; [T0,T0]=0: {all(v == 0 for v in comm)}; V={M.potential(T0)}; <T0,T0>={M.norm(T0)}; metric eq (flat: f=0): {f == 0}; A=a x+b y={a * c + b * s * c} (kappa/16={kappa / 16})')
            # K != 0 fails
            grK = M.gradient(T0, 1)
            print(f'        with K=1 instead: T-eq violated in {sum(1 for v in grK if v != 0)} comps; perturbed c (c*2): {sum(1 for v in M.gradient(M.T0(2 * c, 2 * s * c), 0) if v != 0)} comps nonzero')

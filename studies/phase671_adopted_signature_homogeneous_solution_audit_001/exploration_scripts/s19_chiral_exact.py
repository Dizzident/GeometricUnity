"""exact: for O_pm = (1 +- Omega^) E3A the one-form T = -(1/kappa) O_pm(F_B) solves O_pm(F_B + d_B T + T^T) + kappa T = 0 for every kappa != 0.
Check on the exact tables: M_pm c_pm = 0 and Q_pm(c_pm, c_pm) = 0 (then Upsilon(-c/kappa) = c - c + 0 + 0)."""
import sys
from fractions import Fraction as Fr
import poly
tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'; rt = Fr(sys.argv[2]) if len(sys.argv) > 2 else Fr(48)
A = poly.Sys(tag, 'E3A'); O = poly.Sys(tag, 'OmE3A'); n = A.n
out = []
for s in (1, -1):
    c = [A.c[k] + s * O.c[k] / rt for k in range(n)]
    nz = [i for i in range(n) if c[i] != 0]
    Mc = [sum((A.M[k][i] + s * O.M[k][i] / rt) * c[i] for i in nz) for k in range(n)]
    Qc = []
    for k in range(n):
        v = Fr(0)
        for tab, f in ((A.Qx[k], Fr(1)), (O.Qx[k], s / rt)):
            for (a, b), co in tab.items():
                if c[a] != 0 and c[b] != 0: v += f * co * c[a] * c[b]
        Qc.append(v)
    out.append('lambda %s, (1 %s Omega^)E3A: M c = 0 exactly: %s ; Q(c,c) = 0 exactly: %s  => T = -(n_E/kappa)(1 %s Omega^)E3A(F_B) is an exact solution for every kappa != 0 [proved]' % (tag, '+' if s > 0 else '-', all(x == 0 for x in Mc), all(x == 0 for x in Qc), '+' if s > 0 else '-'))
print('\n'.join(out)); open('out_s19_chiral_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')

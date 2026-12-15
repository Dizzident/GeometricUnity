#!/usr/bin/env python3
"""VERIFIER 681 item 3, structural reason for the family relation (route A, float): N_r = P^-1 sym(P D_r) = N_0 + r N_1.
If N_0 N_1 + N_1 N_0 = 0 and N_1^2 = -N_0^2 then N_r^2 = (1 - r^2) N_0^2 for EVERY r."""
import numpy as np
L = np.load('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/routeA_lin.npz'); Pg = L['Pg']
N0 = np.linalg.solve(Pg, (L['PD0'] + L['PD0'].T) / 2); N1 = np.linalg.solve(Pg, (L['PDO'] + L['PDO'].T) / 2)
s = np.abs(N0 @ N0).max()
print('max |N0 N1 + N1 N0| = %.2e ; max |N1^2 + N0^2| = %.2e ; scale max |N0^2| = %.2e ; max|N0| %.2e max|N1| %.2e' % (np.abs(N0 @ N1 + N1 @ N0).max(), np.abs(N1 @ N1 + N0 @ N0).max(), s, np.abs(N0).max(), np.abs(N1).max()))
# antisymmetric parts too
A0 = np.linalg.solve(Pg, (L['PD0'] - L['PD0'].T) / 2); A1 = np.linalg.solve(Pg, (L['PDO'] - L['PDO'].T) / 2)
print('antisymmetric part: Top^ contribution max |A1| = %.2e (max |A0| %.2e)' % (np.abs(A1).max(), np.abs(A0).max()))

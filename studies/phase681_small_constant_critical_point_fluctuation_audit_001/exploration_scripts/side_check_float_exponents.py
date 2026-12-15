#!/usr/bin/env python3
"""phase681 side check (FLOATING POINT, takes part in no verdict; run once outside the program).
The recorded program contains its own eigenvalue routine (Eig.cs: Householder + shifted QR). With the environment
variable P681_DUMP=<directory> it writes the reduced matrices -(A')^-1 S of the base-momentum sectors as raw doubles.
This script recomputes their eigenvalues with numpy (LAPACK) and prints the same classification, for comparison with
the program's printed counts.   usage: side_check_float_exponents.py <directory>"""
import sys, glob, os
import numpy as np
for f in sorted(glob.glob(os.path.join(sys.argv[1], 'm_*.bin'))):
    n = int(os.path.basename(f)[:-4].split('_')[-1]); m = np.fromfile(f, dtype=np.float64).reshape(n, n)
    ev = np.linalg.eigvals(m); a = np.abs(ev)
    im = int(np.sum((np.abs(ev.real) <= 1e-6 * a) & (a > 0))); re = int(np.sum((np.abs(ev.real) > 1e-6 * a) & (np.abs(ev.imag) <= 1e-6 * a))); cx = n - im - re
    print('%s: n = %d; purely imaginary %d, real %d, complex %d; |s| in [%.4f, %.4f]; largest |Re s| %.4f' % (os.path.basename(f), n, im, re, cx, a.min(), a.max(), np.abs(ev.real).max()))

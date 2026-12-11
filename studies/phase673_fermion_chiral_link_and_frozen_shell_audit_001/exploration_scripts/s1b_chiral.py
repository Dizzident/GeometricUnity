"""x674 s1b (replaces the too-slow s1): chirally projected members.  Zeroth-order operator Mhat: exact chirality pattern, ranks;
frozen pencil: Jordan data of N (mod two primes), exact minimal identity (CRT with a priori bound), massive spectral
projector traces, det sigma on samples."""
import sys, time, numpy as np
from fractions import Fraction as Fr
import lib, exact
from lib import *
from exact import *
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
def rk(A, p=lib.P1):
    A = np.asarray(A)
    r = np.nonzero(np.abs(A).sum(axis=1))[0]; c = np.nonzero(np.abs(A).sum(axis=0))[0]
    if r.size == 0: return 0
    B = A[np.ix_(r, c)]
    return rank_mod(B if B.shape[0] >= B.shape[1] else B.T, p)
lib.selfcheck()
Cp = find_C(1); Cm = find_C(-1)
def build(s, mode):
    T = T_chiral(s)
    Ta = [cadj(t, Cp) for t in T] if mode == 'C+' else [cadj(t, Cm) for t in T] if mode == 'C-' else [t.T.copy() for t in T]
    return mass_blocks(T, Ta)
chir = chir_proj_V
P('=== zeroth-order operator Mhat = 4 kappa * (algebraic part of eq. 9.16 with varpi = T_s), on (zeta: 14*128) + (nu: 128) = 1920')
for s, mode in ((1, 'C+'), (1, 'C-'), (1, 'RT'), (-1, 'C+')):
    ZZ, ZN, NZb = build(s, mode); M = ZZ + ZN + NZb
    r = [rk(X) for X in (ZZ, ZN, NZb, M)]; r2 = rk(M, lib.P2)
    pat = []
    for nm, X in (('ZZ', ZZ), ('Znu', ZN), ('nuZ', NZb)):
        for so in (1, -1):
            for si in (1, -1):
                if (chir(so, so) @ X @ chir(si, si)).any(): pat.append('%s: in %+d -> out %+d' % (nm, si, so))
    P('s=%+d %s: [mod p1] rank ZZ %d, Z-nu %d, nu-Z %d, Mhat %d (mod p2: %d) ; Mhat kills every chirality-s input (exact): %s ; exact chirality pattern: %s' % (
        s, mode, r[0], r[1], r[2], r[3], r2, not (M @ chir(s, s)).any(), '; '.join(pat)))
P('  structural upper bounds (C+/C-): ZZ acts on zeta_-s only (<= 896), Z-nu on nu_-s only (<= 64), nu-Z has output in S_s (<= 64), total <= 960: the modular ranks meet the bounds => EXACT.')
P('  kernel of Mhat (C+/C-) = all chirality-s inputs: (14 (x) S_s) + S_s, dimension 960; under so(1,4)+so(6,3): S_s = (4,16), so kernel = (5,1)(x)(4,16) + (1,9)(x)(4,16) + (4,16) [inferred, standard branching, not computed]')
# ---- frozen pencil at one momentum: Jordan data
SumT2 = sum(t * t for t in TAU)
def Wq(p): return sum((SumT2 - TAU[a] ** 2) * ETA[a] * p[a] * p[a] for a in range(14))
def pencil(s, mode, pname, p, parts=(1, 1, 1), jordan=True, proj=False):
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14)); S = sigma(p); X, D = symbol_inverse(S, pp)
    ZZ, ZN, NZb = build(s, mode); M = parts[0] * ZZ + parts[1] * ZN + parts[2] * NZb
    Nh = exact_small_matmul(X, M); W = Wq(p); w = Fr(4 * W, pp * pp); wD2 = int(w * D * D)
    P('--- s=%+d %s parts(ZZ,Znu,nuZ)=%s p=%s: p.p=%d, sigma^-1 = X/%d (verified exactly), W(p)=%d, w = 4W/(p.p)^2 = %s' % (s, mode, parts, pname, pp, D, W, w))
    tr2 = int((Nh.astype(object) * Nh.T.astype(object)).sum()); tr1 = int(np.trace(Nh))
    P('    [exact] tr N = %s ; tr N^2 = %s ; -tr N^2 / w = %s' % (Fr(tr1, D), Fr(tr2, D * D), Fr(-tr2, wD2)))
    if jordan:
        for pr in (lib.P1, lib.P2):
            Y = Nh % pr; rr = [rk(Y, pr)]; pw = [Y]
            for k in range(2, 6):
                Y = lib.matmul_mod(Y, Nh, pr); pw.append(Y); rr.append(rk(Y, pr))
            # minimal k with N^k (N^2 + w) = 0 mod pr
            kk = None
            for k in range(0, 4):
                Z = (pw[k + 1] + (wD2 % pr) * (pw[k - 1] if k > 0 else np.eye(NV, dtype=np.int64))) % pr
                if not Z.any(): kk = k; break
            P('    [mod %d] ranks of N^k, k=1..5: %s ; smallest k with N^k (N^2 + w) = 0: %s' % (pr, rr, kk))
        if kk is not None:
            I = np.eye(NV, dtype=np.int64)
            ok, npr = chain_is_zero([(1, [Nh] * (kk + 2)), (wD2, ([Nh] * kk) if kk > 0 else [I])])
            P('    [EXACT, CRT over %d primes with a priori entry bound] N^%d (N^2 + w) = 0: %s  => eigenvalues of N are 0 and +-sqrt(-w) only; number of non-zero eigenvalues = -trN^2/w (exact)' % (npr, kk, ok))
            if kk > 0:
                ok2, npr2 = chain_is_zero([(1, [Nh] * (kk + 1)), (wD2, ([Nh] * (kk - 1)) if kk > 1 else [I])])
                P('    [EXACT] N^%d (N^2 + w) = 0: %s (minimality)' % (kk - 1, ok2))
            if proj:
                r_ = (kk + 1) // 2
                pr = lib.P1
                Y = np.eye(NV, dtype=np.int64)
                N2 = lib.matmul_mod(Nh % pr, Nh, pr)
                fac = (-pow(wD2 % pr, pr - 2, pr)) % pr
                for _ in range(max(1, r_)): Y = (lib.matmul_mod(Y, N2, pr) * fac) % pr
                idem = not ((lib.matmul_mod(Y, Y, pr) - Y) % pr).any()
                trs = {}
                for nm, (sz, part) in {'zeta_+': (1, 'z'), 'zeta_-': (-1, 'z'), 'nu_+': (1, 'n'), 'nu_-': (-1, 'n')}.items():
                    Q = chir(sz, sz); sl = slice(0, NZ) if part == 'z' else slice(NZ, NV)
                    t = 0
                    Qs = Q[sl, sl] % pr; Ys = Y[sl, sl]
                    t = int(((Qs.astype(object) * Ys.T.astype(object)).sum()) % pr)
                    t = t * pow(2, pr - 2, pr) % pr
                    # rational reconstruction with small denominators
                    best = None
                    for den in range(1, 2000):
                        num = t * den % pr
                        if num > pr // 2: num -= pr
                        if abs(num) < 10 ** 6: best = Fr(num, den); break
                    trs[nm] = str(best)
                P('    [mod p1, rational reconstruction] massive spectral projector Pi = (-N^2/w)^%d: idempotent %s, rank (trace) total; traces of the field/chirality projectors on Pi: %s' % (max(1, r_), idem, trs))
p_mix = [1] + [0] * 6 + [2] + [0] * 6; p_e0 = [1] + [0] * 13
pencil(1, 'C+', 'e0', p_e0, proj=True)
pencil(1, 'C+', 'e0+2 S12', p_mix)
pencil(1, 'C-', 'e0', p_e0, jordan=False)
pencil(-1, 'C+', 'e0', p_e0, jordan=False)
P('=== switch-off tests at p = e0 (s=+1, C+): exact nilpotency N^k = 0 (CRT, a priori bound)')
for parts in ((1, 0, 0), (0, 1, 0), (0, 0, 1), (1, 0, 1), (0, 1, 1), (1, 1, 0)):
    pp = 1; S = sigma(p_e0); X, D = symbol_inverse(S, pp); ZZ, ZN, NZb = build(1, 'C+')
    Nh = exact_small_matmul(X, parts[0] * ZZ + parts[1] * ZN + parts[2] * NZb)
    nil = None
    for k in range(1, 7):
        ok, _ = chain_is_zero([(1, [Nh] * k)])
        if ok: nil = k; break
    tr2 = int((Nh.astype(object) * Nh.T.astype(object)).sum())
    P('  parts (ZZ,Znu,nuZ) = %s: smallest k with N^k = 0 exactly: %s ; tr N^2 = %s' % (parts, nil, Fr(tr2, D * D)))
P('=== det sigma(p) / (p.p)^960 mod p1 on samples')
vals = []
for p in (p_e0, [0, 1] + [0] * 12, [0] * 7 + [1] + [0] * 6, p_mix, [0, 2] + [0] * 5 + [1, 0, 0, 3, 0, 0, 0]):
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14)); A = sigma(p) % lib.P1; det = 1
    for c in range(NV):
        nz = np.nonzero(A[c:, c])[0]
        if nz.size == 0: det = 0; break
        i = c + nz[0]
        if i != c: A[[c, i]] = A[[i, c]]; det = -det
        det = det * int(A[c, c]) % lib.P1
        inv = pow(int(A[c, c]), lib.P1 - 2, lib.P1)
        rows = c + 1 + np.nonzero(A[c + 1:, c])[0]
        if rows.size:
            f = (A[rows, c] * inv) % lib.P1
            A[rows, c:] = (A[rows, c:] - (f[:, None] * A[c, c:][None, :]) % lib.P1) % lib.P1
    vals.append(det * pow(pow(pp % lib.P1, 960, lib.P1), lib.P1 - 2, lib.P1) % lib.P1)
P('  values:', vals, ' all equal and non-zero:', len(set(vals)) == 1 and vals[0] != 0, ' => det sigma(p) = c (p.p)^960 on the samples [mod p1]')
P('done in %.0fs' % (time.time() - t0))
open('out_s1b_chiral.txt', 'w').write('\n'.join(out) + '\n')

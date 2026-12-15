"""x683: FLOAT. random (T,kappa) at several scales, members r; signatures sig_b = index+ - index- of the four blocks; look for linear relations / bounds."""
import numpy as np, lib683, sys, pickle
FR = lib683.FamR(); rng = np.random.default_rng(3); rows = []
for r in (0.0, 0.5, 2.0, 3.0):
    S = []
    for t in range(1500):
        sc = 10 ** rng.uniform(-2, 1.5); T = FR.sc * rng.normal(size=59) * sc * (rng.random(59) < rng.choice([0.2, 0.5, 1.0])); kap = rng.normal() * 10 ** rng.uniform(-1, 1.5)
        I = FR.indices(T, kap, r)
        if min(min(x[1], x[2]) for x in I) < 1e-9: continue
        S.append([x[0][0] - x[0][1] for x in I]); rows.append((r, T, kap, [x[0] for x in I]))
    S = np.array(S, float); n = len(S)
    print('r', r, 'samples', n, 'sig mean', S.mean(0).round(2), 'min', S.min(0), 'max', S.max(0))
    print('   corr\n', np.corrcoef(S.T).round(3))
    u, s, vt = np.linalg.svd(np.c_[S, np.ones(n)], full_matrices=False); print('   sing values of [sig,1]:', s.round(2), ' smallest right vector', vt[-1].round(3))
    for name, w in (('all +', [1, 1, 1, 1]), ('p+ - p-', [1, -1, 0, 0]), ('k+ - k-', [0, 0, 1, -1]), ('p+ + p-', [1, 1, 0, 0]), ('k+ + k-', [0, 0, 1, 1]), ('+-+-', [1, -1, 1, -1]), ('+--+', [1, -1, -1, 1]), ('++--', [1, 1, -1, -1])):
        v = S @ np.array(w); print('   %-8s range [%d, %d] mean %.2f std %.2f' % (name, v.min(), v.max(), v.mean(), v.std()))
    # extreme joint values: max over samples of sig_a*sa + sig_b*sb normalised
    N = np.array([28, 26, 30, 36.])
    for a in range(4):
        for b in range(a + 1, 4):
            for sb in (1, -1):
                wr = ((N[a] - S[:, a]) / 2 + (N[b] - sb * S[:, b]) / 2); print('   pair %s+ %s%s: smallest total wrong-sign count in random sample %d (and mirrored %d)' % (lib683.NM[a], lib683.NM[b], '+' if sb == 1 else '-', wr.min(), ((N[a] + S[:, a]) / 2 + (N[b] + sb * S[:, b]) / 2).min()))
pickle.dump(rows, open(lib683.HERE + 's1_rows.pkl', 'wb'))

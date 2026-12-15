"""x683: start list for Q2. INHERITED: verifier's search pickles (r = 0; kappa 0, 1, 5), phase681's input_starting_guesses_family.json (r = 1/2, 2, 3; read-only).
OWN: trivial-branch zeros T ~ -c/kappa at large kappa for several r (Newton)."""
import pickle, json, glob, numpy as np, lib683, lib681
FR = lib683.FamR(); S = []
def dedup(lst):
    keep = []
    for T in lst:
        if all(np.abs(T - K).max() > 1e-6 for K in keep): keep.append(T)
    return keep
for kap in ('0.0', '1.0', '5.0'):
    pts = []
    for f in sorted(glob.glob('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/search_0_1_%s_*.pkl' % kap)): pts += [np.array(rw['T']) for rw in pickle.load(open(f, 'rb'))]
    d = dedup(pts); print('r 0 kappa', kap, 'rows', len(pts), 'distinct', len(d))
    S += [dict(T=T, kap=float(kap), r=0.0, src='chk681 r0 k%s' % kap) for T in d]
d = json.load(open('/home/josh/Documents/GitHub/GeometricUnity/studies/phase681_small_constant_critical_point_fluctuation_audit_001/input_starting_guesses_family.json'))
for rt, rv in (('1/2', 0.5), ('2', 2.0), ('3', 3.0)):
    for kap, zs in d['zeros'][rt].items(): S += [dict(T=np.array(z), kap=float(kap), r=rv, src='p681 r%s k%s' % (rt, kap)) for z in zs]
import lib682
for r in (0.0, 0.5, -0.5, 0.9, -0.9, 0.99, 1.01, 1.1, 2.0, 3.0):
    F = lib682.Fam(r)
    for kap in (30.0, 100.0):
        T, ok = lib681.newton_float(F.cW, F.DW, F.QW, -F.cW / kap, kap)
        if ok and np.abs(F.G(T, kap)).max() < 1e-12: S.append(dict(T=T, kap=kap, r=r, src='trivial branch'))
        else: print('trivial start failed', r, kap)
rng = np.random.default_rng(683); perm = rng.permutation(len(S)); S = [S[i] for i in perm]
pickle.dump(S, open(lib683.HERE + 'starts.pkl', 'wb')); print('starts', len(S))
from collections import Counter; print(Counter(s['src'] for s in S))

"""(C): pencil scan in Cl(1,3). 64 displacement components + 10 metric components (symmetric-gauge frame, so no
Lorentz gauge; expected off-shell kernel = 4 diffeomorphisms)."""
import random, sys, json, numpy as np
from fractions import Fraction as Fr
from multiprocessing import Pool
from health import *
from t3_mechanism import projectors, kron, HALF
import la

def rnd(rng): return Fr(rng.choice([-1, 1]) * rng.randint(1, 9), rng.randint(1, 5))

def proj_member(rng, sigma):
    m = [Fr(0)] * NOPS
    for k in HALF:
        v = rnd(rng); m[k] = v; m[partner(k)] = sigma * v
    return m

def structural(M, sigma, s, c):
    """block structure checks for a projected member on branch s = -sigma"""
    Q, PR = projectors(sigma)
    # bases of charge sectors on one-forms
    B = {q: la.nullspace((kron(4, Q) - q * la.frmat(np.eye(64, dtype=int)))).T for q in PR}   # columns
    res = {}
    xis = [[Fr(2), Fr(1, 3), Fr(-5), Fr(7, 2)], [Fr(1), Fr(1), Fr(0), Fr(0)], [Fr(-3), Fr(2, 7), Fr(1), Fr(4)]]
    dets = []; zero_blocks = True; schur_zero = True; cpl_only_minus = True
    for xi in xis:
        K = M.tblock(xi, c, s * c)
        blk = {(q1, q2): B[q1].T @ K @ B[q2] for q1 in PR for q2 in PR}
        for key in [(1, 1), (1, 0), (0, 1), (-1, -1)]:
            zero_blocks &= bool((blk[key] == 0).all())
        dets.append(int_det(K))
        C = M.coupling(xi)
        cpl_only_minus &= bool((B[1].T @ C == 0).all() and (B[0].T @ C == 0).all())
        if dets[-1] != 0:
            S = C.T @ la.inv(K) @ C
            schur_zero &= bool((S == 0).all())
    Mpm = B[1].T @ K @ B[-1]; M00 = B[0].T @ K @ B[0]
    # xi-independence of M and M0
    K2 = M.tblock(xis[0], c, s * c)
    res['blocks (+,+),(+,0),(-,-) vanish'] = zero_blocks
    res['M(+,-) and M(0,0) xi-independent'] = bool(((B[1].T @ K2 @ B[-1]) == Mpm).all() and ((B[0].T @ K2 @ B[0]) == M00).all())
    res['rank M(+,-) of 16'] = la.rank(Mpm); res['rank M(0,0) of 32'] = la.rank(M00)
    res['det T-block at 3 covectors'] = [str(d) for d in dets]
    res['T-block det constant & nonzero'] = len(set(dets)) == 1 and dets[0] != 0
    res['h couples to charge -1 only'] = cpl_only_minus
    res['C^T K^-1 C == 0 exactly (3 generic covectors)'] = schur_zero if dets[0] != 0 else 'n/a (singular)'
    return res

def run(job):
    kind, name, m, kappa, s, sigma = job
    M = Member(m, kappa)
    out = dict(kind=kind, name=name, kappa=str(kappa), s=s, a=str(M.a), b=str(M.b))
    if M.a + s * M.b == 0:
        out['note'] = 'no branch (a + s b = 0)'; return out
    c = kappa / (16 * (M.a + s * M.b)); out['c'] = str(c)
    T0 = M.T0(c, s * c)
    out['T-eq holds'] = all(v == 0 for v in M.gradient(T0, 0))
    out['A'] = str(M.a * c + M.b * s * c)
    Pf = lambda u: M.pencil(line(u), c, s * c)
    Tf = lambda u: M.tblock(line(u), c, s * c)
    if kind.startswith('proj'):
        out['structural'] = structural(M, sigma, s, c)
    # T block alone
    tb = analyze(Tf, n=64, degbound=64, tonly=True)
    out['Tblock'] = dict(kernel=tb['offshell_kernel'], degree=tb['degree'], nonreal=tb['nonreal_roots'], factors=tb['factors'], shells=tb['shells'], jumps=tb.get('inertia_jumps(u,mult,delta_p)'))
    full = analyze(Pf)
    out['full'] = {k: v for k, v in full.items()}
    out['unhealthy_because'] = verdict(full) if 'shells' in full else ['degenerate']
    # null cone detail
    L = shell_local(Pf, 0, full['offshell_kernel'])
    out['nullcone'] = dict(kernel=L['kernel'], residue=L['residue'], chains=L['chains'])
    # is the null-cone kernel's h-part = gauge + TT ?
    Nk = L['N']
    xi0 = line(0)
    gauge = []
    for mu in range(4):
        h = np.zeros((4, 4), dtype=object); h[...] = Fr(0)
        for nu in range(4):
            h[mu, nu] += xi0[nu]; h[nu, mu] += xi0[nu]
        gauge.append([h[a, b] for (a, b) in HIDX])
    tt = [[Fr(int(HIDX[k] == (1, 1))) - Fr(int(HIDX[k] == (2, 2))) for k in range(10)], [Fr(int(HIDX[k] == (1, 2))) for k in range(10)]]
    ref = np.array(gauge + tt, dtype=object)
    hpart = Nk[:, 64:]
    out['nullcone']['h-part inside gauge+TT(helicity 2)'] = la.rank(np.vstack([ref, hpart])) == la.rank(ref)
    out['nullcone']['rank h-part'] = la.rank(hpart)
    out['HEALTHY'] = (len(out['unhealthy_because']) == 0 and L['kernel'] == 6 and L['chains'] == 0 and (L['residue'][0] == 0 or L['residue'][1] == 0) and out['nullcone']['h-part inside gauge+TT(helicity 2)'])
    return out

if __name__ == '__main__':
    rng = random.Random(655004)
    jobs = []
    for i in range(12):
        sigma = 1 if i % 2 == 0 else -1
        kappa = [Fr(1), Fr(-1), Fr(3, 2), Fr(-2, 5)][i % 4]
        jobs.append(('proj', f'proj{i}_sigma{sigma}', proj_member(rng, sigma), kappa, -sigma, sigma))
    # wrong branch for a projected member
    jobs.append(('proj-wrong-branch', 'proj_sigma1_s=+1', proj_member(rng, 1), Fr(1), 1, 1))
    for i in range(12):
        m = [rnd(rng) for _ in range(NOPS)]
        jobs.append(('generic', f'generic{i}', m, [Fr(1), Fr(-1)][i % 2], [1, -1][(i // 2) % 2], 0))
    named = {'E3A': {'first[G;C]': 1, 'second[G,C;G2,C]': -1, 'second[G,A;G2,A]': 1}}
    for n, d in named.items():
        for s in (1, -1):
            jobs.append(('named', n, [Fr(d.get(NAMES[k], 0)) for k in range(NOPS)], Fr(1), s, 0))
    for i, eps in enumerate([Fr(1, 10), Fr(1, 100), Fr(1, 10), Fr(1, 100), Fr(1, 1000), Fr(1, 10)]):
        sigma = 1 if i % 2 == 0 else -1
        m0 = proj_member(rng, sigma); d = [rnd(rng) for _ in range(NOPS)]
        jobs.append(('off-subspace', f'off{i}_eps{eps}', [m0[k] + eps * d[k] for k in range(NOPS)], Fr(1), -sigma, sigma))
    # single-pair and two-pair projected members (non-generic)
    for k in HALF:
        m = [Fr(0)] * NOPS; m[k] = Fr(1); m[partner(k)] = Fr(1)
        jobs.append(('proj-single', NAMES[k] + '+partner', m, Fr(1), -1, 1))
    with Pool(4) as p:
        res = p.map(run, jobs, chunksize=1)
    json.dump(res, open('t4_scan.json', 'w'), indent=1, default=str)
    for r in res:
        print('\n##', r['kind'], r['name'], 'kappa', r['kappa'], 's', r['s'], 'c', r.get('c'), 'A', r.get('A'), r.get('note', ''))
        if 'note' in r: continue
        if 'structural' in r:
            for k, v in r['structural'].items(): print('     ', k, ':', v)
        tb = r['Tblock']
        print('   T block: kernel', tb['kernel'], 'char degree', tb['degree'], 'nonreal', tb['nonreal'], 'shells', [(s['u'], s['mult'], s.get('residue'), s.get('chains')) for s in tb['shells']][:12], 'jumps', tb['jumps'])
        f = r['full']
        print('   full: offshell kernel', f['offshell_kernel'], 'degree', f.get('degree'), 'nonreal', f.get('nonreal_roots'), 'shells', [(s['u'], s['mult'], s.get('kernel'), s.get('residue'), s.get('chains')) for s in f.get('shells', [])][:14], 'jumps', f.get('inertia_jumps(u,mult,delta_p)'))
        print('   null cone:', r['nullcone'])
        print('   HEALTHY:', r['HEALTHY'], '|', r['unhealthy_because'][:6])

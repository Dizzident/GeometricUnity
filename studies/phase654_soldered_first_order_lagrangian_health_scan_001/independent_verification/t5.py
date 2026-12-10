import sys, pickle
from pencil import *
from t2 import rot_generator, to_sym, gauge_vectors
import sympy
from sympy import Matrix, Rational

def frm(M):
    return [[Fr(int(x.p), int(x.q)) for x in M.row(i)] for i in range(M.rows)]

def detail(P, L, nt, labels, A, a, w0=Fr(0), verbose=True):
    n = len(P[0])
    gk = n - rank(peval(P, Fr(7, 3)))
    ls = local_structure(P, w0, gk)
    P0 = peval(P, w0)
    ker = nullspace(P0)
    P1 = [[sum(P[o][i][k] * o * w0 ** (o - 1) for o in range(1, len(P))) for k in range(n)] for i in range(n)]
    res = restrict(P1, ker)
    Vm = to_sym(ker).T
    Lm = to_sym(L)
    M = (Vm.T * Vm).inv() * Vm.T * Lm * Vm
    assert (Vm * M - Lm * Vm).is_zero_matrix
    out = {}
    for m in (0, 1, 2, 3):
        sub = (M * M + m * m * sympy.eye(M.rows)).nullspace()
        if not sub:
            continue
        sub = [list(v) for v in sub]
        vecs = [[sum(Fr(int(c.p), int(c.q)) * ker[i][k] for i, c in enumerate(v)) for k in range(n)] for v in sub]
        r = restrict(P1, vecs)
        out[m] = (len(vecs), inertia(r))
    print('   w0=%s kernel %d generic %d chains>=k %s ; per |helicity|: (dim, residue inertia (p,q,z)) %s' % (w0, len(ker), gk, ls['chains_ge'], out))
    return ker, out

if __name__ == '__main__':
    a = [Fr(1), Fr(0), Fr(0), Fr(1)]
    for s in (1, -1):
        A = Alg(s)
        labels, forms = one_form_basis(A, range(5))
        L = rot_generator(A, labels, True, s)
        for sign in (1, -1):
            P = pickle.load(open('P_bg_s%d_sign%d.pkl' % (s, sign), 'rb'))
            print('s=%d chiral sign %d' % (s, sign))
            ker, out = detail(P, L, 64, labels, A, a)
            # generic kernel: nullspace at two generic points; identify the non-gauge vector
            for wv in (Fr(7, 3), Fr(-5, 11)):
                xi = [a[i] + wv * [Fr(1, 4), 0, 0, Fr(-1, 4)][i] for i in range(4)]
                nsp = nullspace(peval(P, wv))
                gv = gauge_vectors(64, xi)
                # reduce nsp modulo gauge: find vector with T-part non-zero
                Tpart = [v[:64] for v in nsp]
                r = rank(Tpart)
                # extract a combination with non-zero T part
                ext = [v for v in nsp if any(x != 0 for x in v[:64])]
                print('    w=%s: generic kernel %d, rank of T-part %d' % (wv, len(nsp), r))
                if ext:
                    v = ext[0]
                    desc = [(labels[i], str(v[i])) for i in range(64) if v[i] != 0]
                    gr = sorted(set(A.grade[m] for (j, m), _ in desc))
                    print('      extra vector: T grades', gr, ' #T comps', len(desc), ' h part non-zero:', any(x != 0 for x in v[64:]))
                    if len(desc) <= 16:
                        print('      ', desc)

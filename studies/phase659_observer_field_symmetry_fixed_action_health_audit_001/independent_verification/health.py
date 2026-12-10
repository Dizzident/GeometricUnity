from an import *
R = sp.Rational
def health(kv=1, verbose=False, **par):
    """returns (healthy?, list of issues, list of shells (m, w, mult, (pos,neg)))"""
    M = (par.pop('Mfull') if 'Mfull' in par else Mtot(**par)).subs(k,kv)
    issues=[]; shells=[]
    gen = {w:R(17,13)}
    if M.subs(gen).rank() != 33: issues.append('kernel!=10')
    for m in (-2,-1,0,1,2):
        B = block(M,m)
        r = B.subs(gen).rank(); gnull = B.shape[0]-r
        Bn = np.array(B.subs(gen).evalf(30),dtype=complex)
        best=None;bv=0
        for S in itertools.combinations(range(B.shape[0]), r):
            d_ = abs(np.linalg.det(Bn[np.ix_(S,S)]))
            if d_>bv: bv=d_;best=list(S)
        d = sp.Poly(sp.expand(B.extract(best,best).to_DM().det().as_expr()), w)
        # static kernel
        if B.subs(w,0).rank() < r: issues.append('static kernel m=%d'%m)
        # strip w^n
        cf = d.all_coeffs()
        while cf and cf[-1]==0: cf.pop()
        if len(cf)<=1: continue
        cfn = np.array([complex(sp.N(c,40)) for c in cf])
        roots = np.roots(cfn)
        f = sp.lambdify(w, B, 'numpy'); g = sp.lambdify(w, B.diff(w), 'numpy')
        used=[]
        for r0 in roots:
            if any(abs(r0-u_)<1e-5*(1+abs(r0)) for u_ in used): continue
            mult = sum(abs(r0-r1)<1e-5*(1+abs(r0)) for r1 in roots)
            used.append(r0)
            if abs(r0.imag) > 1e-7*(1+abs(r0)):
                issues.append('non-real w m=%d w=%s'%(m, np.round(r0,5))); shells.append((m,r0,mult,None)); continue
            w0 = r0.real
            A = np.array(f(w0),dtype=complex); D = np.array(g(w0),dtype=complex)
            u,s,vh = np.linalg.svd(A)
            tol = 1e-6*s.max()
            N = vh.conj().T[:, s<tol]
            ex = N.shape[1]-gnull
            if ex <= 0:
                # multiple root broadens; retry looser
                N = vh.conj().T[:, s<1e-4*s.max()]; ex = N.shape[1]-gnull
            Rf = (N.conj().T@D@N)*w0; ev = np.linalg.eigvalsh((Rf+Rf.conj().T)/2)
            sc = abs(ev).max() if len(ev) else 1
            pos = int((ev>1e-5*sc).sum()); neg = int((ev<-1e-5*sc).sum())
            shells.append((m, w0, mult, (pos,neg)))
            if ex != mult: issues.append('Jordan/defect m=%d w=%.5f mult=%d modes=%d'%(m,w0,mult,ex))
            if neg>0: issues.append('ghost m=%d w=%.5f'%(m,w0))
            if pos+neg != ex: issues.append('degenerate residue m=%d w=%.5f'%(m,w0))
    return (len(issues)==0), issues, shells
if __name__ == '__main__':
    for par in (dict(E=1,c1=R(1,3)), dict(E=1,ab=1,c1=R(1,3)), dict(E=1,ab=R(1,16),c1=R(5,2)), dict(E=1,ar=1,ab=1,c1=R(1,3)), dict(E=1,ar=-1,ab=1,c1=R(1,3)), dict(E=1,ab=-1,c1=R(1,3)), dict(E=1,ab=-16,c1=R(1,3)),dict(E=1,ab=1,c1=-R(1,3)), dict(E=1,ab=1,c1=2), dict(E=1,ab=1)):
        ok, iss, sh = health(**par)
        print(par, 'HEALTHY' if ok else 'UNHEALTHY', iss[:6])
        print('    shells (m, W=w^2, mult, (pos,neg)):', sorted(set((m_, round(float(abs(w_)**2),6) if abs(w_.imag)<1e-9 else complex(np.round(w_**2,4)), mu_, s_) for m_,w_,mu_,s_ in sh), key=str))

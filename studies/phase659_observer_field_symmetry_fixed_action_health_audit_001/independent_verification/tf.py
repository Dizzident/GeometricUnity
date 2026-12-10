from an import *
R = sp.Rational
p = [-w,0,0,k]
def torsion_solution():
    rows=[]
    for I in range(4):
        for mu in range(4):
            for nu in range(mu+1,4):
                r = sp.zeros(1,NF)
                r[I*4+nu] += sp.I*p[mu]; r[I*4+mu] -= sp.I*p[nu]
                # + w_mu^{I nu} eta_nu - w_nu^{I mu} eta_mu
                for (a,b,s) in ((mu,nu,1),(nu,mu,-1)):
                    if I==b: continue
                    if I<b: r[16+a*6+pidx[(I,b)]] += s*eta[b]
                    else:   r[16+a*6+pidx[(b,I)]] -= s*eta[b]
                rows.append(r)
    T = sp.Matrix.vstack(*rows)
    Tw = T[:,16:40]; Th = T[:,0:16]
    S = -Tw.inv()*Th
    Rm = sp.zeros(NF,19)
    for i in range(16): Rm[i,i]=1
    Rm[16:40,0:16] = S
    for i in range(3): Rm[40+i,16+i]=1
    return Rm.applyfunc(sp.expand)
Rm = torsion_solution()
def reduce(M): return (Rm.H*M*Rm).applyfunc(sp.expand)
if __name__ == '__main__':
    red = {n: reduce(Ms[n]) for n in ('E','c1','c2','c3','c4')}
    Mtf = E*(red['E'] + c1*red['c1']+c2*red['c2']+c3*red['c3']+c4*red['c4'])
    # helicity bases on 19-dim space: project
    Jr = sp.zeros(19,19)
    idx = list(range(16))+[40,41,42]
    for a,i in enumerate(idx):
        for b,j in enumerate(idx): Jr[a,b]=Jz[i,j]
    c13=c1+c3; c14=c1+c4; c123=c1+c2+c3
    exp = {2: 1/(1-c13), 1:(2*c1-c1**2+c3**2)/(2*c14*(1-c13)), 0: c123*(2-c14)/(c14*(1-c13)*(2+c13+3*c2))}
    num = {E:1,k:1,w:R(7,5),c1:R(1,3),c2:R(1,7),c3:R(2,11),c4:R(1,13)}
    print('TF full rank', Mtf.subs(num).rank(), 'of 19 (expect 19-4-6=9)')
    for m in (2,1,0):
        V = sp.Matrix.hstack(*(Jr - sp.I*m*sp.eye(19)).nullspace())
        B = (V.H*Mtf*V).applyfunc(sp.expand)
        r = B.subs(num).rank()
        S = pick_minor(B, num, r)
        d = ddet(B.extract(S,S).subs({E:1,k:1}))
        print('TF m',m,'size',B.shape[0],'rank',r,'det:',d)
        sols = sp.solve(sp.numer(sp.together(d)).subs(w,sp.sqrt(W)), W)
        print('   W roots:', [sp.factor(s) for s in sols], ' expected', sp.factor(exp[m]), ' diff', [sp.simplify(s-exp[m]) for s in sols])
    # eps-only speeds and residue signs
    for ev in (R(1,4),R(1,2),R(3,4)):
        Mn = Mtf.subs({E:1,c1:ev,c2:0,c3:0,c4:0})
        sp_ = [1/(1-ev),(2-ev)/(2*(1-ev)),(2-ev)/((1-ev)*(2+ev))]
        print('eps',ev,'speeds',sp_, [residue_inertia(Mn,{k:1},float(sp.sqrt(s))) for s in sp_])

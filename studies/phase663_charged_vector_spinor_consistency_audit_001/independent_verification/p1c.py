import sympy as sp, random, itertools, sys
from sympy import Matrix, I, Rational as R, zeros, eye
from p1 import *
random.seed(20261210)
def rr(lo=-3,hi=3,den=2):
    return R(random.randint(lo*den,hi*den),den)
def rc(): return rr()+I*rr()
def randherm(m):
    A = zeros(m)
    for i in range(m):
        A[i,i]=rr()
        for j in range(i+1,m):
            A[i,j]=rc(); A[j,i]=sp.conjugate(A[i,j])
    return A
def hyp(a,b,A):
    b = Matrix(b)
    return sp.nsimplify(sp.expand(2*a*A.det() - 3*(b.H*A.adjugate()*b)[0,0]))
def predict(a,b,A):
    """study's criterion, literal: on hypersurface, a of healthy sign (negative in MY convention), A PSD on b-perp."""
    b = Matrix(b)
    if hyp(a,b,A)!=0: return 'off'
    perp = b.H.nullspace()
    P = Matrix.hstack(*perp)
    G = (P.H*A*P).applyfunc(sp.expand)
    ine = inertia(G)
    return 'on;a<0=%s;Aperp=%s'%(a<0, ine)
def show(tag,n,a,b,A,verbose=False):
    h,N32,N12,out = analyse(n,a,b,A)
    print(tag, "| a=%s b=%s A=%s | pred=%s | healthy=%s N3/2=%d N1/2=%d"%(a,list(b),A.tolist(),predict(a,b,A),h,N32,N12)); sys.stdout.flush()
    for hh,r in out.items():
        if verbose or hh==R(1,2):
            print("      h=%5s size=%d absent=%d gauge=%d gdeg=%s divisor=%s phys=%s Tfull=%s %s"%(hh,r['size'],r['absent'],r['gauge'],r.get('gauge_deg'),r.get('divisor'),r.get('phys'),r.get('Tinertia_full'),r.get('why')))
    return h,N32,N12,out

for n in (1,2):
    print("=== n=%d random OFF hypersurface"%n)
    cnt=0; unhealthy=0; inert=set()
    for t in range(12 if n==1 else 6):
        a = rr() or R(1); b=[rc() for _ in range(n+1)]; A=randherm(n+1)
        if hyp(a,b,A)==0: continue
        h,N32,N12,out = analyse(n,a,b,A)
        cnt+=1; unhealthy += (not h); inert.add(out[R(1,2)]['Tinertia_full'])
    print("   members %d unhealthy %d ; helicity-1/2 T inertias seen: %s"%(cnt,unhealthy,inert))
    print("=== n=%d random ON hypersurface (a solved)"%n)
    agree=0; tot=0
    for t in range(14 if n==1 else 8):
        b=[rc() for _ in range(n+1)]; A=randherm(n+1)
        if t%2==0:
            # bias towards positive A-perp: A = G^dag diag(x, +..) G style
            Gm = Matrix(n+1,n+1,lambda i,j: rc())
            D = sp.diag(*([rr()]+[abs(rr())+1 for _ in range(n)]))
            A = (Gm.H*D*Gm).applyfunc(sp.expand)
            b = list(Gm.H*Matrix([1]+[0]*n))
        if A.det()==0: continue
        a = sp.nsimplify(sp.expand(3*(Matrix(b).H*A.adjugate()*Matrix(b))[0,0]/(2*A.det())))
        if a==0: continue
        h,N32,N12,out = analyse(n,a,b,A)
        pr = predict(a,b,A)
        ph = (a<0) and pr.endswith('(%d, 0, 0)'%n)
        tot+=1; agree += (ph==h)
        r=out[R(1,2)]
        print("   a=%s pred=%s -> healthy=%s (N3/2,N1/2)=(%d,%d) gauge=%d gdeg=%s %s"%(a,pr,h,N32,N12,r['gauge'],r.get('gauge_deg'),'' if ph==h else '  <<< DISAGREE'))
    print("   agreement %d/%d"%(agree,tot))

print("=== degenerate loci, n=1")
show("A=diag(1,0), b=(1,0), a=-1 (phi1 absent; literal formula says ON)",1,R(-1),[1,0],sp.diag(1,0))
show("A=0, b=(1,1), a=-1 (literal formula ON)",1,R(-1),[1,1],zeros(2))
show("multiplier: A=diag(1,0), b=(1,1), a=-1",1,R(-1),[1,1],sp.diag(1,0))
show("multiplier: A=diag(1,0), b=(1,1), a=+1",1,R(1),[1,1],sp.diag(1,0))
show("multiplier: A=diag(-1,0), b=(1,1), a=-1",1,R(-1),[1,1],sp.diag(-1,0))
show("multiplier: A=diag(1,0), b=(0,1), a=-1",1,R(-1),[0,1],sp.diag(1,0))
show("multiplier: A=diag(-3/2,0), b=(1,1), a=-1",1,R(-1),[1,1],sp.diag(R(-3,2),0))
show("hyperbolic: A=offdiag, b=(1,0), a=-1",1,R(-1),[1,0],Matrix([[0,1],[1,0]]))
show("hyperbolic: A=offdiag, b=(0,1), a=-1",1,R(-1),[0,1],Matrix([[0,1],[1,0]]))
show("hyperbolic: A=offdiag, b=(1,1), a=-1",1,R(-1),[1,1],Matrix([[0,1],[1,0]]))
show("hyperbolic: A=offdiag, b=(1,-1), a=-1",1,R(-1),[1,-1],Matrix([[0,1],[1,0]]))
show("hyperbolic: A=[[0,1],[1,1]], b=(1,0), a=-1",1,R(-1),[1,0],Matrix([[0,1],[1,1]]))
show("on hyp, A-perp null but coupled: A=[[-3/2,1],[1,0]]... ",1,R(-1),[1,0],Matrix([[R(-3,2),1],[1,0]]))
show("a=0,b!=0, A pos",1,R(0),[1,0],sp.diag(1,1))
show("a=0,b!=0, A indef on bperp",1,R(0),[1,0],sp.diag(1,-1))
show("a=0,b=(1,1), A=diag(1,2)",1,R(0),[1,1],sp.diag(1,2))
show("a=0,b=0, A pos",1,R(0),[0,0],sp.diag(1,1))
show("on hyp rank drop: a=-1,b=(1,0),A=diag(-3/2,0)",1,R(-1),[1,0],sp.diag(R(-3,2),0))
show("on hyp indefinite: a=-1,b=(1,0),A=diag(-3/2,-1)",1,R(-1),[1,0],sp.diag(R(-3,2),-1))
show("on hyp strict: a=-1,b=(1,0),A=diag(-3/2,1)",1,R(-1),[1,0],sp.diag(R(-3,2),1),verbose=True)

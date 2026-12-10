from d4_c1c2 import *
def gram(S,kval=3,h=R(1,2)):
    Km=S.blocks()[h].subs(k,kval); A=Km.diff(E)
    out={}
    for E0 in (-kval,kval):
        ns=Km.subs(E,E0).nullspace()
        if not ns: continue
        Nn=Matrix.hstack(*ns); Gm=(Nn.H*A*Nn).applyfunc(sp.simplify); out[E0]=Gm
    return out
def c4curve(c2): return -(39*c2**2-6*c2+3)/sp.Integer(36)
c2s=sp.symbols('c2',real=True)
print("== massless-kernel Gram (hel 1/2) along the curve A=0 of the 14D-covariant shift family (nu decoupled, n1=1)")
for c2v in (1,0,R(1,2),-1,2,R(1,13),5,-5):
    c2v=sp.Rational(c2v); Gs=gram(M1(c2v,c4curve(c2v),1,0,0,4,1))
    for E0,Gm in Gs.items():
        print(f"  c2={c2v}: root E={E0}: det Gram={sp.factor(Gm.det())} trace={sp.simplify(Gm.trace())} eig={[sp.nsimplify(e) for e in Gm.eigenvals(multiple=True)]}")
print("== symbolic c2 (on curve): determinant of the massless Gram, basis-independent sign")
S=M1(c2s,c4curve(c2s),1,0,0,4,1); Km=S.blocks()[R(1,2)].subs(k,3); A=Km.diff(E)
K0=Km.subs(E,-3); ns=K0.nullspace(); print("   kernel dim",len(ns))
Nn=Matrix.hstack(*ns); Gm=(Nn.H*A*Nn).applyfunc(sp.simplify); print("   det Gram =",sp.factor(Gm.det()),"; Gram =",Gm.applyfunc(sp.factor))
print("== same with nu couplings n2,n3 on the curve at c2=1 (RS point) and c2=0")
for c2v,n2v,n3v in ((1,R(1,2),0),(1,0,R(1,3)),(1,R(1,2),R(2,3)),(0,R(1,2),R(1,3))):
    Gs=gram(M1(sp.Rational(c2v),c4curve(sp.Rational(c2v)),1,n2v,n3v,4,1))
    for E0,Gm in Gs.items(): print(f"  c2={c2v} n2={n2v} n3={n3v}: E={E0}: kernel {Gm.shape[0]} det Gram={sp.factor(Gm.det())} eig={[sp.nsimplify(e) for e in Gm.eigenvals(multiple=True)]}")
    c=content(M1(sp.Rational(c2v),c4curve(sp.Rational(c2v)),1,n2v,n3v,4,1)); print("     ",{x:c[x] for x in ('healthy','massive','massless','other')},[d[3] for d in c['desc'] if d[0]=='1/2'])

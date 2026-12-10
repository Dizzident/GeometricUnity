# A3: base x internal bookkeeping by weights (complexified so(4)+so(10) inside so(14)); exact multisets.
import itertools
from fractions import Fraction as F
from collections import Counter
h=F(1,2)
def spin(n,sign): return Counter(tuple(h*s for s in ss) for ss in itertools.product((1,-1),repeat=n) if (ss.count(-1)%2==0)==(sign>0))
def vec(n): return Counter(tuple(F(sg) if i==j else F(0) for i in range(n)) for j in range(n) for sg in (1,-1))
def tens(a,b):
    c=Counter()
    for u,m in a.items():
        for v,n in b.items(): c[tuple(x+y for x,y in zip(u,v))]+=m*n
    return c
def sub(a,b):
    c=Counter(a); c.subtract(b); assert all(v>=0 for v in c.values()); return +c
def cat(a,b):  # product rep on base(2 slots) x internal(5 slots)
    c=Counter()
    for u,m in a.items():
        for v,n in b.items(): c[u+v]+=m*n
    return c
# base: L = even sign product, R = odd.  RS_R := vec(x)R - L  (the vector-spinor whose gamma-trace is L), RS_L := vec(x)L - R
L=spin(2,1); Rr=spin(2,-1); V4=vec(2)
RSR=sub(tens(V4,Rr),L); RSL=sub(tens(V4,L),Rr)
s16=spin(5,1); s16p=spin(5,-1); V10=vec(5)
r144=sub(tens(V10,s16),s16p); r144p=sub(tens(V10,s16p),s16)
base={'L':L,'R':Rr,'RS_R':RSR,'RS_L':RSL}; inte={'16':s16,"16'":s16p,'144':r144,"144'":r144p}
def dim(c): return sum(c.values())
assert dim(r144)==144 and dim(RSR)==6
def hw(c):  # weight maximal for a generic dominant functional
    return max(c.keys(),key=lambda w: tuple(w))
def decompose(c):
    c=Counter(c); out=Counter()
    while c:
        w=hw(c); found=None
        for bn,b in base.items():
            for iname,i in inte.items():
                p=cat(b,i)
                if hw(p)==w: found=(bn,iname,p)
        assert found, w
        mult=c[w]; out[(found[0],found[1])]+=mult
        for u,m in found[2].items():
            c[u]-=m*mult; assert c[u]>=0
        c=+c
    return out
# 14D: slots 0,1 base; 2..6 internal. S+ : even number of minus signs overall.
Sp=spin(7,1); Sm=spin(7,-1); V14=vec(7)
def show(nm,c):
    d=decompose(c); print(f" {nm:28s} dim {dim(c):4d}: "+" + ".join(f"{m}({a};{b})" for (a,b),m in sorted(d.items()))); return d
dSp=show("S+",Sp); dSm=show("S-",Sm)
full_m=tens(V14,Sm); full_p=tens(V14,Sp)
show("Lambda1 x S-",full_m)
t832=sub(full_m,Sp); d832=show("832 = Lambda1xS- minus S+",t832)
t832p=sub(full_p,Sm); d832p=show("832' = Lambda1xS+ minus S-",t832p)
# conjugation (real form, recalled from phase660): (L;16)<->(R;16'), (RS_L;16)<->(RS_R;16'), (L;144)<->(R;144') etc.
# signed index of a complex content: count L-type pieces only: n(L;Y) - n(L;Y')   [R-type pieces are the conjugates]
def index(d):
    return dict(half16=d[('L','16')]-d[('L',"16'")], threehalf16=d[('RS_L','16')]-d[('RS_L',"16'")], half144=d[('L','144')]-d[('L',"144'")])
prop=Counter(); 
for d in (dSp, dSp, d832, d832p): prop.update(d)     # nu (S+), tau (S+), 832, 832'
print(" proposal content nu + tau + 832 + 832':"," + ".join(f"{m}({a};{b})" for (a,b),m in sorted(prop.items())))
print(" signed indices (L-type count, Y minus Y'):",index(prop))
print("   unsigned L-type 16-like spin-1/2 pieces: (L;16) =",prop[('L','16')],", (L;16') =",prop[('L',"16'")])
print(" for comparison, all-single-handed nu + Lambda1xS-:",index(dSp+decompose(full_m)))
print(" 832 alone:",index(d832)," 832' alone:",index(d832p)," sum:",index(d832+d832p))

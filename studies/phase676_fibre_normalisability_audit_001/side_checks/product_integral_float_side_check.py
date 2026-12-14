# side check only (floats; not used in any verdict): Weber-Schafheitlin values at non-half-integer orders
import mpmath as mp
mp.mp.dps=25
def I(mu,nu):
    f=lambda x: mp.besselj(mu,x)*mp.besselj(nu,x)/x
    a=mp.quad(f,[0,1,5,10,20,40]); 
    # tail 40..inf by asymptotic-averaged quadrature
    b=mp.quadosc(f,[40,mp.inf],omega=2)
    return a+b
for mu,nu in [(0.3,0.3),(2.3,0.3),(1.3,0.3),(4.3,0.3),(0.9,0.2)]:
    ex = 1/(2*nu) if mu==nu else 2*mp.sin(mp.pi*(mu-nu)/2)/(mp.pi*(mu**2-nu**2))
    print(mu,nu,I(mu,nu),ex)

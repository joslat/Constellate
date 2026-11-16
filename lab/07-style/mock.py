import math, html
G='#0f1626'; P='#141d33'; R='#1a2642'; PR='#22304f'; LN='#27324d'; LS='#7380a2'; T='#f0efec'; T2='#c3c2b7'; T3='#9299ab'
BLUE='#3987e5'; ORANGE='#d95926'; AQUA='#199e70'; WARN='#fab219'; CRIT='#d03b3b'
W,H=1440,906
o=[]
def a(s): o.append(s)
def tx(x,y,s,size=13,fill=T,weight=400,anchor='start',fam='Inter',ls=0,op=1):
    a(f'<text x="{x}" y="{y}" font-family="{fam}" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}" letter-spacing="{ls}" opacity="{op}">{html.escape(s)}</text>')
def mono(x,y,s,size=12,fill=T2,anchor='start'): tx(x,y,s,size,fill,400,anchor,'JetBrains Mono')
def cap(x,y,s,fill=T3,anchor='start'): tx(x,y,s.upper(),10.5,fill,500,anchor,'Inter',0.5)
def rect(x,y,w,h,fill='none',stroke='none',sw=1,rx=0,dash='',op=1):
    d=f' stroke-dasharray="{dash}"' if dash else ''
    a(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"{d} opacity="{op}"/>')
def line(x1,y1,x2,y2,stroke=LN,sw=1,dash='',op=1):
    d=f' stroke-dasharray="{dash}"' if dash else ''
    a(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="round"{d} opacity="{op}"/>')
def circ(cx,cy,r,fill='none',stroke='none',sw=1,dash='',op=1,fo=1):
    d=f' stroke-dasharray="{dash}"' if dash else ''
    a(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{fill}" fill-opacity="{fo}" stroke="{stroke}" stroke-width="{sw}"{d} opacity="{op}"/>')
def hexpts(cx,cy,r): return ' '.join(f'{cx+r*math.cos(math.pi/3*i):.1f},{cy+r*math.sin(math.pi/3*i):.1f}' for i in range(6))
def poly(pts,fill='none',stroke=T2,sw=1.5,op=1,fo=1,dash=''):
    d=f' stroke-dasharray="{dash}"' if dash else ''
    a(f'<polygon points="{pts}" fill="{fill}" fill-opacity="{fo}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round"{d} opacity="{op}"/>')
def diamond(cx,cy,s,**k): poly(f'{cx},{cy-s} {cx+s},{cy} {cx},{cy+s} {cx-s},{cy}',**k)
def star(cx,cy,r,**k):
    pts=[]
    for i in range(10):
        rr=r if i%2==0 else r*0.45; ang=-math.pi/2+math.pi/5*i
        pts.append(f'{cx+rr*math.cos(ang):.1f},{cy+rr*math.sin(ang):.1f}')
    poly(' '.join(pts),**k)
def arc(cx,cy,r,a0,a1,stroke,sw=2.5,op=1):
    x0=cx+r*math.cos(math.radians(a0)); y0=cy+r*math.sin(math.radians(a0)); x1=cx+r*math.cos(math.radians(a1)); y1=cy+r*math.sin(math.radians(a1))
    big=1 if (a1-a0)%360>180 else 0
    a(f'<path d="M {x0:.1f} {y0:.1f} A {r} {r} 0 {big} 1 {x1:.1f} {y1:.1f}" fill="none" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="round" opacity="{op}"/>')
def disc(cx,cy,hue,m,r=9):
    circ(cx,cy,r,G,hue,1.75); tx(cx,cy+3,m,8,T,700,'middle')
def btn(x,y,w,label,kind='outline',h=30,dash=''):
    if kind=='primary': rect(x,y,w,h,T,'none',0,6); tx(x+w/2,y+h/2+4.5,label,12.5,G,600,'middle')
    else: rect(x,y,w,h,'none',T if dash else LS,1.25 if dash else 1,6,dash); tx(x+w/2,y+h/2+4.5,label,12.5,T,500,'middle')
a(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}">')
rect(0,0,W,H,G)
# ---------- stage canvas
SX0,SX1,SY0,SY1=48,1080,40,748
cap(72,74,'Workspace now'); tx(72,102,'shop',20,T,600); tx(72,124,'3 agents  ·  2 tasks  ·  1 waiting on you',13,T2)
cx,cy=572,412
circ(cx,cy,178,'none',LN,1.25,'3 6')
E='#3a4766'
for (x1,y1,x2,y2) in [(470,400,528,360),(552,362,612,424),(620,438,572,494),(626,430,672,474),(552,340,632,304),(478,310,528,344),(512,462,470,414)]: line(x1,y1,x2,y2,E,1)
# docks
line(268,412,394,412,LN,1); line(862,256,720,330,LN,1); line(862,566,722,500,LN,1)
# nodes (neutral matter)
a(f'<rect x="404" y="388" width="132" height="26" rx="13" fill="{G}" stroke="{T2}" stroke-width="1.5"/>'); tx(470,405.5,'checkout retry',12,T2,500,'middle')
diamond(540,350,23,stroke=T,sw=2,fill='none'); diamond(540,350,15,stroke=T2,sw=1.5,fill=G); circ(556,333,4.5,ORANGE)
tx(574,346,'D-12  Retry with backoff',12.5,T,600); tx(574,362,'decision · declared',11,T3)
diamond(642,298,11,stroke=T2,sw=1.5,fill=G); tx(660,302,'D-9  superseded',11.5,T3)
star(468,302,12,stroke=T2,sw=1.5,fill=G); tx(486,306,'Gateway limit',11.5,T2)
star(500,470,11,stroke=T2,sw=1.5,fill=G)
circ(620,432,9,G,T2,1.5); mono(636,436,'PaymentClient.cs',11,T2)
circ(680,482,9,G,T2,1.5); mono(696,486,'RetryPolicy.cs',11,T2)
circ(566,502,9,G,T2,1.5); mono(582,506,'CheckoutTests.cs',11,T2)
rect(690,388,13,13,G,ORANGE,1.75,2); line(686,400,628,426,ORANGE,1.25)
# CP waiting on you
hx,hy=236,412
circ(hx,hy,45,'none',LN,2); arc(hx,hy,45,-90,150,WARN,3)
poly(hexpts(hx,hy,30),G,BLUE,2.5); tx(hx,hy+5,'CP',14,T,700,'middle')
diamond(hx-40,hy-44,7,stroke=WARN,sw=1.5,fill=WARN,fo=0.28)
tx(hx,hy+72,'Copilot',13,T,600,'middle'); tx(hx,hy+89,'waiting on you  ·  0:42',11.5,T3,400,'middle')
a(f'<path d="M 522 352 C 440 330, 350 360, 270 398" fill="none" stroke="{BLUE}" stroke-width="2" stroke-linecap="round"/>')
for (px,py) in [(470,341),(396,349),(322,371)]: circ(px,py,3,BLUE)
# CC working
hx,hy=892,238
arc(hx,hy,45,-200,70,ORANGE,2.5);
for i,(dx,dy) in enumerate([(52,-22),(60,-34),(66,-47)]): circ(hx+dx,hy+dy,2.4,ORANGE,op=1-0.25*i)
poly(hexpts(hx,hy,30),ORANGE,ORANGE,2.5,fo=0.2); tx(hx,hy+5,'CC',14,T,700,'middle')
tx(hx,hy+72,'Claude Code',13,T,600,'middle'); tx(hx,hy+89,'working  ·  turn 6',11.5,T3,400,'middle')
a(f'<path d="M 864 250 C 800 300, 760 350, 704 392" fill="none" stroke="{ORANGE}" stroke-width="1.75" stroke-linecap="round"/>')
# CX resting
hx,hy=892,586
circ(hx,hy,45,'none',LN,2)
poly(hexpts(hx,hy,30),G,AQUA,2.5,op=0.6); tx(hx,hy+5,'CX',14,T,700,'middle',op=0.8)
tx(hx,hy+72,'Codex',13,T,600,'middle'); tx(hx,hy+89,'resting',11.5,T3,400,'middle')
# overseer
poly(hexpts(120,676,20),G,T,1.5); poly(hexpts(120,676,14.5),'none',T,1.25)
tx(150,673,'Overseer',12,T2,500); tx(150,689,'drafted 1 answer',11,T3)
# ---------- side panel
PX=1080
rect(PX,40,360,756,P); line(PX,40,PX,796,LN)
tx(PX+20,65,'Inspector',13,T,600); rect(PX+20,77,58,2,T); tx(PX+104,65,'Conversation',13,T2); tx(PX+208,65,'Memory',13,T2); line(PX,80,1440,80,LN)
diamond(PX+26,104,6,stroke=T2,sw=1.25,fill='none'); cap(PX+40,108,'Decision'); mono(1420,108,'D-12',11.5,T3,'end')
tx(PX+20,138,'Retry payments with backoff',15,T,600)
tx(PX+20,162,'Retry failed payment calls up to five times,',13,T2); tx(PX+20,182,'doubling the wait each time.',13,T2)
y=216
cap(PX+20,y,'Source'); disc(PX+29,y+16,ORANGE,'CC'); tx(PX+46,y+20.5,'Claude Code  ·  session 1  ·  14:02',12.5,T)
cap(PX+20,y+48,'Basis'); tx(PX+20,y+68,'Declared, by an agent',12.5,T)
cap(PX+20,y+96,'Question'); tx(PX+20,y+116,'Which retry policy for PaymentClient?',12.5,T)
cap(PX+20,y+144,'File'); mono(PX+20,y+164,'.mind/Decision/D-12.md',12,T2)
line(PX+20,400,1420,400,LN); cap(PX+20,424,'Given to  ·  2')
disc(PX+29,446,BLUE,'CP'); tx(PX+46,450.5,'Copilot  ·  session 3',12.5,T); tx(1420,450.5,'14:09  ·  overseer',11.5,T3,400,'end')
disc(PX+29,476,AQUA,'CX'); tx(PX+46,480.5,'Codex  ·  session 2',12.5,T); tx(1420,480.5,'14:05  ·  recall',11.5,T3,400,'end')
line(PX+20,504,1420,504,LN); cap(PX+20,528,'Acts')
btn(PX+20,540,84,'Correct','primary'); btn(PX+112,540,56,'Pin');
rect(PX+176,540,92,30,'none',LS,1,6); line(PX+189,550,PX+197,560,CRIT,1.75); line(PX+197,550,PX+189,560,CRIT,1.75); tx(PX+232,559.5,'Retract',12.5,T,500,'middle')
cap(PX+20,604,'Show in'); btn(PX+20,616,76,'Canvas',h=28); btn(PX+104,616,84,'Timeline',h=28); btn(PX+196,616,80,'Memory',h=28)
# ---------- time strip
rect(48,748,1032,48,P); line(48,748,1080,748,LN)
rect(70,764,3.5,14,T2); rect(78,764,3.5,14,T2); mono(98,776.5,'14:11:32',12.5,T)
line(190,772,980,772,LN,2)
for (x,w,c,yy) in [(210,90,BLUE,763),(380,60,BLUE,763),(560,130,BLUE,763),(300,220,ORANGE,770.5),(620,300,ORANGE,770.5),(250,80,AQUA,778),(470,110,AQUA,778)]: rect(x,yy,w,3,c,rx=1.5)
rect(690,763,290,3,WARN,rx=1.5,op=0.9); diamond(690,756,4,stroke=WARN,sw=1.25,fill=WARN,fo=0.28)
circ(980,772,6.5,T)
rect(1000,759,62,26,'none',T,1.5,13); circ(1016,772,3.5,T); tx(1027,776.5,'Live',12.5,T,600)
# ---------- foot
rect(0,796,W,104,P); line(0,796,W,796,LN)
cap(72,821,'Waiting on you  ·  1')
rect(210,802,574,28,R,LS,1,6); diamond(228,816,6,stroke=WARN,sw=1.5,fill=WARN,fo=0.28); disc(252,816,BLUE,'CP'); tx(270,820.5,'Which retry policy should PaymentClient use?',12.5,T); tx(772,820.5,'0:42',11.5,T3,400,'end')
btn(796,802,196,"Use the overseer's draft",'outline',28,'5 4'); btn(1000,802,64,'Open','outline',28)
line(48,836,W,836,LN)
rect(64,843,1236,36,R,T,2,6)
rect(72,849,174,24,PR,'none',0,5); disc(87,861,BLUE,'CP'); tx(102,865.5,'Copilot  ·  session 3',12,T,500)
tx(260,866,'Use the backoff policy from D-12, and keep the cap at five retries.',13,T)
rect(1312,843,36,36,'none',LS,1,6); rect(1326,851,8,13,'none',T2,1.5,4); a(f'<path d="M 1322 861 a 8 8 0 0 0 16 0" fill="none" stroke="{T2}" stroke-width="1.5"/>'); line(1330,869,1330,873,T2,1.5)
rect(1356,843,68,36,T,'none',0,6); tx(1390,866,'Send',13,G,600,'middle')
tx(72,893,'To Copilot, session 3  ·  answers its question now, in place',11.5,T3); tx(1424,893,'Enter to send  ·  Shift+Enter for a new line',11.5,T3,400,'end')
# ---------- rail
rect(0,40,48,756,P); line(48,40,48,796,LN)
for (dx,dy) in [(0,0),(8,0),(0,8),(8,0+8)]: rect(17+dx,57+dy,5.5,5.5,'none',T3,1.25,1)
rect(6,96,36,34,R,'none',0,6); rect(0,99,2.5,28,T); poly(hexpts(24,113,8.5),'none',T,1.5); circ(24,113,2,T); circ(38,100,3.5,WARN)
line(15,158,31,158,T3,1.5); line(15,164,26,164,T3,1.5); line(15,170,33,170,T3,1.5)
diamond(24,212,7.5,stroke=T3,sw=1.5,fill='none')
# ---------- scope bar
rect(0,0,W,40,P); line(0,40,W,40,LN)
tx(16,26,'‹',17,T3); tx(36,26,'›',17,T3)
tx(68,25,'Everything',13,T2); tx(140,25,'›',13,T3); tx(154,25,'shop',13,T,600)
disc(528,20,BLUE,'CP'); tx(543,24.5,'Copilot',12.5,T); diamond(600,20,5,stroke=WARN,sw=1.25,fill=WARN,fo=0.28)
disc(636,20,ORANGE,'CC'); tx(651,24.5,'Claude Code',12.5,T); arc(742,20,5,-150,60,ORANGE,1.75)
disc(770,20,AQUA,'CX'); tx(785,24.5,'Codex',12.5,T); circ(832,20,4,'none',T3,1.25)
circ(900,20,3.5,T); tx(910,24.5,'Live',12.5,T,600)
rect(980,7,340,26,R,LN,1,6); tx(992,24.5,'Search, or ask the mind',12.5,T3); mono(1310,24.5,'Ctrl K',11,T3,'end')
line(1352,20,1362,20,T3,1.25); rect(1384,15,10,10,'none',T3,1.25); line(1416,15,1426,25,T3,1.25); line(1426,15,1416,25,T3,1.25)
a('</svg>')
open('night-chart.svg','w').write('\n'.join(o))

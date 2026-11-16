import math, html, os
from PIL import ImageFont
G,P,R,PR,LN,LS,T,T2,T3='#0f1626','#141d33','#1a2642','#22304f','#27324d','#7380a2','#f0efec','#c3c2b7','#9299ab'
BLUE,ORANGE,AQUA,WARN,CRIT,GOOD='#3987e5','#d95926','#199e70','#fab219','#d03b3b','#0ca30c'
HUE={'CP':BLUE,'CC':ORANGE,'CX':AQUA}; NAME={'CP':'Copilot','CC':'Claude Code','CX':'Codex'}
W=1440; OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'out'); os.makedirs(OUT,exist_ok=True); E='#3a4766'
FR='/usr/share/fonts/opentype/inter/Inter-Regular.otf'; FB='/usr/share/fonts/opentype/inter/Inter-SemiBold.otf'; FM='/root/.fonts/JetBrainsMono-Regular.ttf'
_fc={}
def tw(s,size=13,weight=400,fam='Inter'):
    p=FM if fam!='Inter' else (FB if weight>=600 else FR); k=(p,size)
    if k not in _fc: _fc[k]=ImageFont.truetype(p,int(size*8))
    return _fc[k].getlength(s)/8
def wrap(s,width,size=13,weight=400,fam='Inter'):
    out=[];cur=''
    for w_ in s.split(' '):
        t=(cur+' '+w_).strip()
        if tw(t,size,weight,fam)<=width or not cur: cur=t
        else: out.append(cur); cur=w_
    if cur: out.append(cur)
    return out
o=[]
def a(s): o.append(s)
def begin(h=900):
    o.clear(); a(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {h}" width="{W}" height="{h}"><defs><pattern id="hatch" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><line x1="0" y1="0" x2="0" y2="7" stroke="{T2}" stroke-width="1.5"/></pattern></defs>'); rect(0,0,W,h,G)
def end(name): a('</svg>'); open(f'{OUT}/{name}.svg','w').write('\n'.join(o))
def tx(x,y,s,size=13,fill=T,weight=400,anchor='start',fam='Inter',ls=0,op=1,deco=''):
    d=f' text-decoration="{deco}"' if deco else ''
    a(f'<text x="{x:.1f}" y="{y:.1f}" font-family="{fam}" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}" letter-spacing="{ls}" opacity="{op}"{d}>{html.escape(s)}</text>')
def mono(x,y,s,size=12,fill=T2,anchor='start',op=1,deco=''): tx(x,y,s,size,fill,400,anchor,'JetBrains Mono',0,op,deco)
def cap(x,y,s,fill=T3,anchor='start'): tx(x,y,s.upper(),10.5,fill,500,anchor,'Inter',0.5)
def para(x,y,s,width,size=13,fill=T2,lh=None,weight=400):
    lh=lh or round(size*1.5)
    for ln in wrap(s,width,size,weight): tx(x,y,ln,size,fill,weight); y+=lh
    return y
def _d(dash): return f' stroke-dasharray="{dash}"' if dash else ''
def rect(x,y,w,h,fill='none',stroke='none',sw=1,rx=0,dash='',op=1,fo=1): a(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{rx}" fill="{fill}" fill-opacity="{fo}" stroke="{stroke}" stroke-width="{sw}"{_d(dash)} opacity="{op}"/>')
def line(x1,y1,x2,y2,stroke=LN,sw=1,dash='',op=1): a(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="round"{_d(dash)} opacity="{op}"/>')
def circ(cx,cy,r,fill='none',stroke='none',sw=1,dash='',op=1,fo=1): a(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r}" fill="{fill}" fill-opacity="{fo}" stroke="{stroke}" stroke-width="{sw}"{_d(dash)} opacity="{op}"/>')
def path(d,stroke=T,sw=2,dash='',op=1,fill='none'): a(f'<path d="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round"{_d(dash)} opacity="{op}"/>')
def hexpts(cx,cy,r): return ' '.join(f'{cx+r*math.cos(math.pi/3*i):.1f},{cy+r*math.sin(math.pi/3*i):.1f}' for i in range(6))
def poly(pts,fill='none',stroke=T2,sw=1.5,op=1,fo=1,dash=''): a(f'<polygon points="{pts}" fill="{fill}" fill-opacity="{fo}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round"{_d(dash)} opacity="{op}"/>')
def diamond(cx,cy,s,**k): poly(f'{cx},{cy-s} {cx+s},{cy} {cx},{cy+s} {cx-s},{cy}',**k)
def star(cx,cy,r,**k):
    pts=[]
    for i in range(10):
        rr=r if i%2==0 else r*0.45; ang=-math.pi/2+math.pi/5*i; pts.append(f'{cx+rr*math.cos(ang):.1f},{cy+rr*math.sin(ang):.1f}')
    poly(' '.join(pts),**k)
def arc(cx,cy,r,a0,a1,stroke,sw=2.5,op=1):
    x0=cx+r*math.cos(math.radians(a0)); y0=cy+r*math.sin(math.radians(a0)); x1=cx+r*math.cos(math.radians(a1)); y1=cy+r*math.sin(math.radians(a1))
    path(f'M {x0:.1f} {y0:.1f} A {r} {r} 0 {1 if (a1-a0)%360>180 else 0} 1 {x1:.1f} {y1:.1f}',stroke,sw,op=op)
def disc(cx,cy,m,r=9,op=1): circ(cx,cy,r,G,HUE[m],1.75,op=op); tx(cx,cy+3,m,8,T,700,'middle',op=op)
def ohex(cx,cy,r=8): poly(hexpts(cx,cy,r),G,T,1.25); poly(hexpts(cx,cy,r*0.62),'none',T,1)
def btn(x,y,label,kind='o',h=30,w=None):
    w=w or tw(label,12.5,500)+26+(14 if kind=='x' else 0)
    if kind=='p': rect(x,y,w,h,T,'none',0,6); tx(x+w/2,y+h/2+4.5,label,12.5,G,600,'middle')
    elif kind=='x': rect(x,y,w,h,'none',LS,1,6); line(x+12,y+h/2-4,x+20,y+h/2+4,CRIT,1.75); line(x+20,y+h/2-4,x+12,y+h/2+4,CRIT,1.75); tx(x+w/2+8,y+h/2+4.5,label,12.5,T,500,'middle')
    elif kind=='off': rect(x,y,w,h,'none',LN,1,6); tx(x+w/2,y+h/2+4.5,label,12.5,T3,500,'middle')
    else: rect(x,y,w,h,'none',T if kind=='d' else LS,1.25 if kind=='d' else 1,6,'5 4' if kind=='d' else ''); tx(x+w/2,y+h/2+4.5,label,12.5,T,500,'middle')
    return x+w+8
def sg(x,y,st,hue=T2):
    if st=='work': arc(x,y,5,-150,60,hue,1.75)
    elif st=='wait': diamond(x,y,5,stroke=WARN,sw=1.25,fill=WARN,fo=0.28)
    elif st=='rest': circ(x,y,4,'none',T3,1.25)
    elif st=='stall': poly(f'{x-4},{y-5} {x+4},{y-5} {x-4},{y+5} {x+4},{y+5}',stroke=WARN,sw=1.25)
    elif st=='pause': rect(x-4,y-5,2.5,10,T2); rect(x+1.5,y-5,2.5,10,T2)
    elif st=='fail': line(x-4,y-4,x+4,y+4,CRIT,1.75); line(x+4,y-4,x-4,y+4,CRIT,1.75)
    else: line(x-4,y,x+4,y,T3,1.5)
def agent(x,y,m,st,sub='',r=30,name=True,op=1):
    hue=HUE[m]; R2=r+15
    if st=='work':
        arc(x,y,R2,-200,70,hue,2.5,op)
        for i,(dx,dy) in enumerate([(1.16,-.49),(1.33,-.76),(1.47,-1.04)]): circ(x+dx*R2,y+dy*R2,2.4,hue,op=(1-0.25*i)*op)
        poly(hexpts(x,y,r),hue,hue,2.5,op,0.2)
    else:
        if st in('wait','stall','rest'): circ(x,y,R2,'none',LN,2,op=op)
        if st=='wait': arc(x,y,R2,-90,150,WARN,3,op); diamond(x-r-10,y-r-14,7,stroke=WARN,sw=1.5,fill=WARN,fo=0.28)
        if st=='stall': arc(x,y,R2,-90,40,WARN,3,op); sg(x-r-10,y-r-14,'stall')
        if st=='pause': sg(x-r-6,y-r-8,'pause')
        if st=='fail': sg(x-r-6,y-r-8,'fail')
        poly(hexpts(x,y,r),G,CRIT if st=='fail' else hue,2.5,(0.6 if st=='rest' else 1)*op)
    tx(x,y+r/6,m,r*0.47,T,700,'middle',op=op)
    if name:
        tx(x,y+R2+27,NAME[m],13,T,600,'middle',op=op)
        if sub: tx(x,y+R2+44,sub,11.5,T3,400,'middle',op=op)
def nd(kind,x,y,label='',sub='',sel=False,author=None,op=1,stroke=T2,lx=None,ml=False,lf=T2):
    s={'dec':14,'fact':11,'file':9,'evt':6.5}.get(kind,0)
    if kind=='dec':
        if sel: diamond(x,y,s+8,stroke=T,sw=2,fill='none')
        diamond(x,y,s,stroke=stroke,sw=1.5,fill=G,op=op)
    elif kind=='fact': star(x,y,s,stroke=stroke,sw=1.5,fill=G,op=op)
    elif kind=='file':
        if sel: circ(x,y,s+6,'none',T,2)
        circ(x,y,s,G,stroke,1.5,op=op)
    elif kind=='evt': rect(x-s,y-s,2*s,2*s,G,stroke,1.75,2,op=op)
    elif kind=='task':
        w=tw(label,12,500)+28; rect(x-w/2,y-13,w,26,G,stroke,1.5,13,op=op)
        if sel: rect(x-w/2-5,y-18,w+10,36,'none',T,2,18)
        tx(x,y+4.5,label,12,lf,500,'middle',op=op); return
    if author: circ(x+s*0.95,y-s*0.95,4.5,HUE[author],op=op)
    if label:
        lx=lx if lx is not None else x+s+(14 if sel else 9)
        ly=y+4-(7 if sub else 0)
        if ml: mono(lx,ly,label,11,lf,op=op)
        else: tx(lx,ly,label,12,lf,600 if sel else 400,op=op)
        if sub: tx(lx,y+12,sub,11,T3,op=op)
def toicon(kind,x,y):
    if kind in HUE: disc(x,y,kind)
    elif kind=='mind': circ(x,y,7.5,'none',T2,1.25,'2.5 2.5')
    elif kind=='task': rect(x-9,y-5,18,10,'none',T2,1.25,5)
    else: ohex(x,y,8)
def composer(c,h):
    lines=wrap(c.get('text') or c.get('ph',''),236,13)[:3]; ih=64 if len(lines)<=2 else 84; top=h-(ih+72); dis=c.get('off',False); typed=bool(c.get('text')) and not dis
    line(1080,top,1440,top,LN)
    lab=c['to'][1]; cw=tw(lab,12,500)+38; rect(1096,top+10,cw,24,PR,'none',0,5); toicon(c['to'][0],1110,top+22); tx(1124,top+26,lab,12,T,500)
    if c.get('note'): tx(1424,top+26,c['note'],11.5,T3,400,'end')
    rect(1096,top+42,328,ih,P if dis else R,LN if dis else (T if typed else LS),2 if typed else 1,6)
    for i,ln in enumerate(lines): tx(1108,top+65+20*i,ln,13,T if typed else T3)
    by=top+42+ih-34
    rect(1356,by,28,28,'none',LN if dis else LS,1,6); rect(1366,by+6,8,11,'none',T3 if dis else T2,1.4,4); path(f'M 1363 {by+15} a 7 7 0 0 0 14 0',T3 if dis else T2,1.4); line(1370,by+22,1370,by+24,T3 if dis else T2,1.4)
    if dis: rect(1390,by,28,28,'none',LN,1,6); path(f'M 1404 {by+20} V {by+9} M 1399 {by+14} L 1404 {by+9} L 1409 {by+14}',T3,1.75)
    else: rect(1390,by,28,28,T,'none',0,6); path(f'M 1404 {by+20} V {by+9} M 1399 {by+14} L 1404 {by+9} L 1409 {by+14}',G,2)
    tx(1096,h-12,c.get('deliver',''),11.5,T3)
    return top
def stage(lane=False,h=900): return (48,40,1080,h-48-(40 if lane else 0))
def head(label,title,sub=''):
    cap(72,74,label); tx(72,102,title,20,T,600)
    if sub: tx(72,124,sub,13,T2)
def frame(crumbs,view=1,tab=0,st=None,lane=None,mode='live',clock='14:11:32',handle=1.0,comp=None,filt=None,dots=(),h=900):
    st=st or {'CP':'wait','CC':'work','CX':'rest'}; sy1=h-48-(40 if lane else 0)
    rect(1080,40,360,h-40,P); line(1080,40,1080,h,LN); x=1100
    for i,t in enumerate(('Inspector','Conversation','Memory')):
        w_=tw(t,13,600 if i==tab else 400); tx(x,65,t,13,T if i==tab else T2,600 if i==tab else 400)
        if i==tab: rect(x,77,w_,2,T)
        x+=w_+26
    line(1080,80,1440,80,LN)
    cy0=composer(comp,h) if comp else h
    # time strip
    rect(48,sy1,1032,48,P); line(48,sy1,1080,sy1,LN); ty=sy1+24; hx=190+790*handle
    if mode=='live': rect(70,ty-7,3.5,14,T2); rect(78,ty-7,3.5,14,T2)
    else: poly(f'70,{ty-7} 82,{ty} 70,{ty+7}',T2,T2,1)
    mono(98,ty+4.5,clock,12.5,T); line(190,ty,980,ty,LN,2)
    for (x0,w_,c,dy) in [(210,90,BLUE,-9),(380,60,BLUE,-9),(560,130,BLUE,-9),(300,220,ORANGE,-1.5),(620,300,ORANGE,-1.5),(250,80,AQUA,6),(470,110,AQUA,6)]:
        if x0<hx: rect(x0,ty+dy,min(w_,hx-x0),3,c,rx=1.5)
        if x0+w_>hx: rect(max(x0,hx),ty+dy,x0+w_-max(x0,hx),3,c,rx=1.5,op=0.25)
    if st.get('CP')=='wait' and mode=='live': rect(690,ty-9,290,3,WARN,rx=1.5,op=0.9); diamond(690,ty-16,4,stroke=WARN,sw=1.25,fill=WARN,fo=0.28)
    circ(hx,ty,6.5,T)
    if mode=='live': rect(1000,ty-13,62,26,'none',T,1.5,13); circ(1016,ty,3.5,T); tx(1027,ty+4.5,'Live',12.5,T,600)
    else: rect(960,ty-13,104,26,'none',LS,1,13); tx(1012,ty+4.5,'Return to live',12,T,500,'middle')
    # attention lane
    if lane:
        ly=h-40; rect(48,ly,1032,40,P); line(48,ly,1080,ly,LN); cap(72,ly+25,f'Waiting on you  ·  {len(lane)}'); x=210
        for (m,text,timer,buttons) in lane:
            cw=tw(text,12.5)+62+tw(timer,11.5)+20; rect(x,ly+6,cw,28,R,LS,1,6); sg(x+18,ly+20,'wait'); disc(x+42,ly+20,m); tx(x+60,ly+24.5,text,12.5,T); tx(x+cw-12,ly+24.5,timer,11.5,T3,400,'end'); x+=cw+12
            for (lb,kd) in buttons: x=btn(x,ly+6,lb,kd,28)
    # rail
    rect(0,40,48,h-40,P); line(48,40,48,h,LN)
    for i in range(4):
        cy=64+48*i; sel=(i==view); c=T if sel else T3
        if sel: rect(6,cy-17,36,34,R,'none',0,6); rect(0,cy-14,2.5,28,T)
        if i==0:
            for (dx,dy) in [(0,0),(8,0),(0,8),(8,8)]: rect(17+dx,cy-7+dy,5.5,5.5,'none',c,1.25,1)
        elif i==1: poly(hexpts(24,cy,8.5),'none',c,1.5); circ(24,cy,2,c)
        elif i==2: line(15,cy-6,31,cy-6,c,1.5); line(15,cy,26,cy,c,1.5); line(15,cy+6,33,cy+6,c,1.5)
        else: diamond(24,cy,7.5,stroke=c,sw=1.5,fill='none')
        if i in dots: circ(38,cy-13,3.5,WARN)
    # scope bar
    rect(0,0,W,40,P); line(0,40,W,40,LN); tx(16,26,'‹',17,T3); tx(36,26,'›',17,T3); x=68
    for i,cname in enumerate(crumbs):
        last=(i==len(crumbs)-1); tx(x,25,cname,13,T if last else T2,600 if last else 400); x+=tw(cname,13,600 if last else 400)+8
        if not last: tx(x,25,'›',13,T3); x+=14
    x=max(x+28,560)
    for m in ('CP','CC','CX'):
        op=0.45 if (filt and filt!=m) else 1; disc(x+9,20,m,op=op); tx(x+24,24.5,NAME[m],12.5,T,op=op); w_=tw(NAME[m],12.5); sg(x+24+w_+12,20,st.get(m,'off'),HUE[m])
        if filt==m: rect(x,35,24+w_+22,2,T)
        x+=24+w_+36
    if mode=='live': circ(x+8,20,3.5,T); tx(x+18,24.5,'Live',12.5,T,600)
    else: circ(x+8,20,3.5,'none',T2,1.25); tx(x+18,24.5,'Replay  '+clock,12.5,T,600)
    rect(1040,7,268,26,R,LN,1,6); tx(1052,24.5,'Search, or ask the mind',12.5,T3); mono(1298,24.5,'Ctrl K',11,T3,'end')
    line(1352,20,1362,20,T3,1.25); rect(1384,15,10,10,'none',T3,1.25); line(1416,15,1426,25,T3,1.25); line(1426,15,1416,25,T3,1.25)
    return cy0
def thread(items,y=104,x=1100,w=320):
    for it in items:
        k=it[0]
        if k in('you','agent','over','mind'):
            time,text=it[2],it[3]; lines=wrap(text,w-(14 if k!='agent' else 0),13); hgt=20+len(lines)*19; tx0=x+(14 if k!='agent' else 0)
            if k=='you': rect(x,y-11,2,hgt,T); tx(tx0,y,'You',12,T,600)
            elif k=='agent': disc(x+9,y-4,it[1]); tx(x+24,y,NAME[it[1]],12,T,600)
            else: line(x+1,y-10,x+1,y-11+hgt,T,1.75,'4 3'); tx(tx0,y,'The mind' if k=='mind' else 'Overseer',12,T,600)
            tx(x+w,y,time,11,T3,400,'end')
            for i,ln in enumerate(lines): tx(tx0,y+20+19*i,ln,13,T if k=='you' else T2)
            y+=hgt+6
            if len(it)>4:
                bx=tx0
                for (lb,kd) in it[4]: bx=btn(bx,y,lb,kd,28)
                y+=36
            y+=12
        elif k=='tool': mono(x,y,'> '+it[1],11.5,T3); y+=20
        elif k=='gate': rect(x,y-16,w,32,R,LS,1,6); sg(x+16,y,'wait'); tx(x+32,y+4.5,it[1],12.5,T,600); tx(x+w-12,y+4.5,it[2],11.5,T3,400,'end'); y+=40
        elif k=='code':
            hgt=14+len(it[1])*17; rect(x,y-14,w,hgt,R,LN,1,6)
            for i,ln in enumerate(it[1]): mono(x+10,y+3+17*i,ln,10.5,T2)
            y+=hgt+10
        elif k=='sep': cap(x,y,it[1]); y+=22
        elif k=='hl': rect(x-8,y-18,w+16,it[1],PR,'none',0,6)
    return y
def insp(kind,label,idt,title,body,rows,y=108,x=1100,w=320):
    if kind=='dec': diamond(x+6,y-4,6,stroke=T2,sw=1.25,fill='none')
    elif kind=='task': rect(x-1,y-9,16,10,'none',T2,1.25,5)
    elif kind=='fact': star(x+6,y-4,7,stroke=T2,sw=1.25,fill='none')
    elif kind in HUE: disc(x+8,y-4,kind)
    else: poly(hexpts(x+6,y-4,6.5),'none',T2,1.25)
    cap(x+22,y,label); mono(x+w,y,idt,11.5,T3,'end'); y+=30
    y=para(x,y,title,w,15,T,21,600)+3; y=para(x,y,body,w,13,T2,20)+14 if body else y+8
    for (lab,val,k) in rows:
        cap(x,y,lab); y+=20
        if k=='mono': mono(x,y,val,12,T2); y+=28
        elif k in HUE: disc(x+9,y-4,k); tx(x+26,y,val,12.5,T); y+=28
        else: y=para(x,y,val,w,12.5,T,18)+10
    return y
def given(y,title,rows,x=1100,w=320):
    line(x,y,x+w,y,LN); cap(x,y+24,title); y+=46
    for (m,left,right) in rows: disc(x+9,y-4,m); tx(x+26,y,left,12.5,T); tx(x+w,y,right,11.5,T3,400,'end'); y+=30
    return y-6
def acts(y,items,title='Acts',x=1100,w=320):
    line(x,y,x+w,y,LN); cap(x,y+24,title); bx=x
    for (lb,kd) in items: bx=btn(bx,y+36,lb,kd)
    return y+82

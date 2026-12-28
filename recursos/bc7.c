// BC7 modo 6 com mipmaps, gravado direto em DDS. Compilado como DLL e chamado pelo texturas.py
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#include <math.h>
static const int W[16]={0,4,9,13,17,21,26,30,34,38,43,47,51,55,60,64};
static void put(uint8_t*o,int*p,unsigned v,int n){for(int i=0;i<n;i++,(*p)++)if(v>>i&1)o[*p>>3]|=1<<(*p&7);}
static float tenta(const float px[16][4],const float a[4],const float b[4],int E[2][4],int P[2],int I[16]){
  float best=1e30f;
  for(int pb=0;pb<4;pb++){int e[2][4],p[2]={pb&1,pb>>1},id[16];float er=0;
    for(int c=0;c<4;c++){const float v[2]={a[c],b[c]};for(int k=0;k<2;k++){int q=(int)floorf((v[k]-p[k])/2+.5f);e[k][c]=q<0?0:q>127?127:q;}}
    float pal[16][4];for(int i=0;i<16;i++)for(int c=0;c<4;c++)pal[i][c]=((64-W[i])*(e[0][c]*2+p[0])+W[i]*(e[1][c]*2+p[1])+32)>>6;
    for(int j=0;j<16&&er<best;j++){float m=1e30f;for(int i=0;i<16;i++){float d=0;for(int c=0;c<4;c++){float t=px[j][c]-pal[i][c];d+=t*t;}if(d<m){m=d;id[j]=i;}}er+=m;}
    if(er<best){best=er;memcpy(E,e,sizeof e);memcpy(P,p,sizeof p);memcpy(I,id,sizeof id);}}
  return best;}
static void bloco(const float px[16][4],uint8_t*o){
  float m[4]={0},C[4][4]={{0}},v[4]={1,1,1,1};int E[2][4],P[2],I[16],e2[2][4],p2[2],i2[16];
  for(int i=0;i<16;i++)for(int c=0;c<4;c++)m[c]+=px[i][c]/16;
  for(int i=0;i<16;i++)for(int c=0;c<4;c++)for(int d=0;d<4;d++)C[c][d]+=(px[i][c]-m[c])*(px[i][d]-m[d]);
  {int k=0;for(int c=1;c<4;c++)if(C[c][c]>C[k][k])k=c;for(int c=0;c<4;c++)v[c]=C[k][c];}
  for(int k=0;k<8;k++){float t[4]={0},n=0;for(int c=0;c<4;c++){for(int d=0;d<4;d++)t[c]+=C[c][d]*v[d];n+=t[c]*t[c];}if(n<1e-9f)break;n=1/sqrtf(n);for(int c=0;c<4;c++)v[c]=t[c]*n;}
  float n=0;for(int c=0;c<4;c++)n+=v[c]*v[c];n=n>0?1/sqrtf(n):0;for(int c=0;c<4;c++)v[c]*=n;
  float lo=1e30f,hi=-1e30f,a[4],b[4];for(int i=0;i<16;i++){float d=0;for(int c=0;c<4;c++)d+=(px[i][c]-m[c])*v[c];if(d<lo)lo=d;if(d>hi)hi=d;}
  for(int c=0;c<4;c++){a[c]=m[c]+v[c]*lo;b[c]=m[c]+v[c]*hi;}
  float er=tenta(px,a,b,E,P,I);
  for(int k=0;k<3&&er>0;k++){ // minimos quadrados com os indices atuais
    float aa=0,ab=0,bb=0,x[4]={0},y[4]={0};for(int i=0;i<16;i++){float t=W[I[i]]/64.f,s=1-t;aa+=s*s;ab+=s*t;bb+=t*t;for(int c=0;c<4;c++){x[c]+=s*px[i][c];y[c]+=t*px[i][c];}}
    float D=aa*bb-ab*ab;if(fabsf(D)<1e-6f)break;for(int c=0;c<4;c++){a[c]=(x[c]*bb-y[c]*ab)/D;b[c]=(y[c]*aa-x[c]*ab)/D;}
    float r=tenta(px,a,b,e2,p2,i2);if(r<er){er=r;memcpy(E,e2,sizeof E);memcpy(P,p2,sizeof P);memcpy(I,i2,sizeof I);}else break;}
  if(I[0]>7){for(int c=0;c<4;c++){int t=E[0][c];E[0][c]=E[1][c];E[1][c]=t;}int t=P[0];P[0]=P[1];P[1]=t;for(int i=0;i<16;i++)I[i]=15-I[i];}
  int p=0;memset(o,0,16);put(o,&p,64,7);for(int c=0;c<4;c++){put(o,&p,E[0][c],7);put(o,&p,E[1][c],7);}put(o,&p,P[0],1);put(o,&p,P[1],1);for(int i=0;i<16;i++)put(o,&p,I[i],i?4:3);}
__declspec(dllexport) int dds(const uint8_t*src,int w,int h,int mips,const wchar_t*arq){
  FILE*f=_wfopen(arq,L"wb");if(!f)return 0;
  uint32_t H[37]={0};H[0]=0x20534444;H[1]=124;H[2]=0xA1007;H[3]=h;H[4]=w;H[5]=((w+3)/4)*((h+3)/4)*16;H[7]=mips;H[19]=32;H[20]=4;H[21]=0x30315844;H[27]=0x401008;H[32]=98;H[33]=3;H[35]=1;
  fwrite(H,4,37,f);float*im=malloc(sizeof(float)*4*w*h);for(int i=0;i<w*h*4;i++)im[i]=src[i];
  for(int k=0;k<mips;k++){int bw=(w+3)/4,bh=(h+3)/4;uint8_t*o=malloc((size_t)bw*bh*16);
    for(int y=0;y<bh;y++)for(int x=0;x<bw;x++){float px[16][4];for(int i=0;i<16;i++){int X=x*4+i%4,Y=y*4+i/4;if(X>=w)X=w-1;if(Y>=h)Y=h-1;memcpy(px[i],im+4*(Y*w+X),16);}bloco(px,o+16*(y*bw+x));}
    fwrite(o,16,(size_t)bw*bh,f);free(o);
    int nw=w>1?w/2:1,nh=h>1?h/2:1;float*q=malloc(sizeof(float)*4*nw*nh);
    for(int y=0;y<nh;y++)for(int x=0;x<nw;x++){float s[4]={0},wa=0,al=0;for(int i=0;i<4;i++){int X=x*2+(i&1),Y=y*2+(i>>1);if(X>=w)X=w-1;if(Y>=h)Y=h-1;const float*p=im+4*(Y*w+X);float a=p[3]+.01f;for(int c=0;c<3;c++)s[c]+=p[c]*a;wa+=a;al+=p[3];}float*d=q+4*(y*nw+x);for(int c=0;c<3;c++)d[c]=s[c]/wa;d[3]=al/4;}
    free(im);im=q;w=nw;h=nh;}
  free(im);fclose(f);return 1;}

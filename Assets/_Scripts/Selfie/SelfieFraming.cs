using UnityEngine;
using Pose = DeadWave.ZedPortrait.Pose;

namespace DeadWave
{
    // Normalized print coordinates, measured from the upper left. The survivor
    // stays in front, at the original scale, in both exports.
    internal sealed class SelfieFraming
    {
        internal readonly struct Shot
        {
            internal readonly float x,top,height;
            internal Shot(float x,float top,float height)
            {
                this.x=x;this.top=top;this.height=height;
            }
        }

        readonly bool tall;
        readonly float aspect;
        int[] area;
        int cols,rows;
        bool dirty,placed;
        Pose lastPose;
        Shot current;

        internal SelfieFraming(bool tall)
        {
            this.tall=tall;
            aspect=tall?9f/16:16f/9;
        }

        // Integral image of the matte, kept at quarter resolution. Consume it
        // synchronously before the next inference can reuse its byte buffer.
        internal void SetMask(byte[] mask,int width,int height)
        {
            cols=width/4;rows=height/4;
            int stride=cols+1;
            if(area==null || area.Length!=stride*(rows+1))area=new int[stride*(rows+1)];
            for(int y=0;y<rows;y++)
            {
                int src=(height-1-y*4-2)*width+2;
                int dst=(y+1)*stride+1;
                int row=0;
                for(int x=0;x<cols;x++,src+=4,dst++)
                {
                    if(mask[src]>158)row++; // Matte.shader rejects confidence <= .62
                    area[dst]=area[dst-stride]+row;
                }
            }
            dirty=true;
        }

        float Covered(float left,float top,float right,float bottom)
        {
            int l=Mathf.FloorToInt(left*cols),r=Mathf.CeilToInt(right*cols);
            int a=Mathf.FloorToInt(top*rows),b=Mathf.CeilToInt(bottom*rows);
            int stride=cols+1;
            int count=area[b*stride+r]-area[b*stride+l]-area[a*stride+r]+area[a*stride+l];
            return (float)count/((r-l)*(b-a));
        }

        internal Shot Place(Pose pose)
        {
            if(!dirty && placed && lastPose==pose)return current;
            bool raised=pose==Pose.Photographer, victory=pose==Pose.Victory;
            float idealTop=tall ? .31f:.20f;
            float height=tall?1.44f:raised ? .78f:1.18f;
            var best=new Shot(.665f,idealTop,height);
            if(area==null)return best;
            float minCost=float.PositiveInfinity;
            // Bounds in rig metres about the head centre, down from the hat.
            // The raised camera extends to the left. The V extends to the right.
            for(int size=0;size<=6;size++)
            {
                float scale=1-size*.08f;
                float dy=scale/height,dx=dy/aspect;
                float left=(raised ? .182f:.135f)*dx;
                float right=(victory ? .258f:raised ? .135f:.183f)*dx;
                float bottom=(raised ? .336f:.704f)*dy;
                const int steps=32;
                for(int i=0;i<=steps;i++)
                {
                    float x=Mathf.Lerp(.036f+left,.964f-right,(float)i/steps);
                    float preference=Mathf.Abs(Mathf.Abs(x-.5f)-.20f);
                    for(int j=0;j<=10;j++)
                    {
                        float y=(tall ? .12f:.20f)+j*.027f;
                        if(y+bottom>.804f)break;
                        float face=Covered(x-.135f*dx,y,x+.135f*dx,y+.336f*dy);
                        float camera=raised
                            ? Covered(x-left,y+.14f*dy,x+.04f*dx,y+.27f*dy)
                            : Covered(x+.002f*dx,y+.536f*dy,x+.183f*dx,y+bottom);
                        float hand=victory?Covered(x+.082f*dx,y+.10f*dy,x+right,y+.35f*dy):0;
                        float cost=80*face+(raised?90:24)*camera+14*hand+
                            2.2f*(1-scale)+2*Mathf.Abs(y-idealTop)+preference;
                        // Prefer a steady shot over marginal gains. Actual overlap
                        // can override the previous side even on the shutter frame.
                        if(placed)
                        {
                            if((current.x<.5f)!=(x<.5f))cost+=.23f;
                            if(lastPose==pose)
                            {
                                float movement=Mathf.Abs(x-current.x)+Mathf.Abs(y-current.top);
                                cost+=.8f*movement;
                                if(movement>.001f || Mathf.Abs(current.height*dy-1)>.001f)cost+=.065f;
                            }
                        }
                        if(cost>=minCost)continue;
                        minCost=cost;
                        best=new Shot(x,y,1/dy);
                    }
                }
            }
            dirty=false;placed=true;lastPose=pose;
            return current=best;
        }
    }
}

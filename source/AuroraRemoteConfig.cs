using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using SimpleJSON;

namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        private static readonly string MzRemoteConfigEndpoint="https://aimcore.lovable.app/api/public/v1/config";
        public static bool MzRemoteConfigReady;
        public static string MzRemoteTitleText="AIM CORE";
        public static string MzRemoteSubtitleText="Premium Gaming Interface";
        public static string MzRemoteSupportName="Support Channel";
        public static string MzRemoteSupportLink="https://t.me/aimcorerobo";
        public static float MzRemoteMenuSize=1f;
        public static Color MzRemoteAccent=new Color(.7176f,.4784f,1f,1f);
        // Dashboard-controlled presentation metadata only. These values rename,
        // show, or hide UI rows; they do not invoke gameplay functionality.
        private static readonly Dictionary<string,string> MzRemoteOptionNames=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string,bool> MzRemoteOptionVisible=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        private static UnityWebRequest MzRemoteRequest;
        private static float MzRemoteNextPoll;

        public static void MzRemoteConfigInit()
        {
            MzRemoteConfigReady=false;
            MzRemoteNextPoll=0;
            MzRemoteBeginRequest();
        }

        private static void MzRemoteBeginRequest()
        {
            if(MzRemoteRequest!=null)return;
            try{
                MzRemoteRequest=UnityWebRequest.Get(MzRemoteConfigEndpoint);
                MzRemoteRequest.timeout=8;
                MzRemoteRequest.SetRequestHeader("Content-Type","application/json");
                MzRemoteRequest.SetRequestHeader("Cache-Control","no-store");
                MzRemoteRequest.SetRequestHeader("Pragma","no-cache");
                MzRemoteRequest.SendWebRequest();
            }catch(Exception){MzRemoteRequest=null;MzRemoteNextPoll=Time.realtimeSinceStartup+3f;}
        }

        public static void MzRemoteConfigTick()
        {
            if(MzRemoteRequest!=null){
                if(!MzRemoteRequest.isDone)return;
                var request=MzRemoteRequest;MzRemoteRequest=null;
                try{
                    if(String.IsNullOrEmpty(request.error)&&request.responseCode>=200&&request.responseCode<300){
                        MzRemoteApply(request.downloadHandler==null?"":request.downloadHandler.text);
                    }
                }catch(Exception){}finally{try{request.Dispose();}catch(Exception){}}
                MzRemoteNextPoll=Time.realtimeSinceStartup+3f;
                return;
            }
            if(Time.realtimeSinceStartup>=MzRemoteNextPoll)MzRemoteBeginRequest();
        }

        private static void MzRemoteApply(string json)
        {
            if(String.IsNullOrEmpty(json)||json.Length>65536)return;
            try{
                var root=JSONNode.Parse(json);
                if(root==null||!root.IsObject)return;

                var app=root["app"];
                if(app!=null&&!app.IsNull){
                    // Maintenance/kill-switch values are intentionally not consumed here:
                    // dashboard availability must never prevent the local menu UI from opening.
                }

                var menu=root["menu"];
                if(menu!=null&&!menu.IsNull){
                    var title=menu["title"];if(title!=null&&!title.IsNull&&!String.IsNullOrEmpty(title.Value))MzRemoteTitleText=title.Value;
                    var subtitle=menu["subtitle"];if(subtitle!=null&&!subtitle.IsNull&&!String.IsNullOrEmpty(subtitle.Value))MzRemoteSubtitleText=subtitle.Value;
                    var size=menu["menuSize"];if(size!=null&&!size.IsNull)MzRemoteMenuSize=Mathf.Clamp(float.Parse(size.Value,System.Globalization.CultureInfo.InvariantCulture)/100f,.75f,1.5f);
                }

                var options=root["options"];
                if(options!=null&&!options.IsNull&&options.IsObject){
                    foreach(var entry in options){
                        var id=entry.Key;
                        var node=entry.Value;
                        if(node==null||node.IsNull)continue;
                        if(node.IsString){
                            if(!String.IsNullOrEmpty(node.Value))MzRemoteOptionNames[id]=node.Value;
                            MzRemoteOptionVisible[id]=true;
                        }else if(node.IsObject){
                            var name=node["name"];
                            if(name!=null&&!name.IsNull&&!String.IsNullOrEmpty(name.Value))MzRemoteOptionNames[id]=name.Value;
                            var enabled=node["enabled"];
                            if(enabled!=null&&!enabled.IsNull){
                                bool visible=true;
                                if(Boolean.TryParse(enabled.Value,out visible))MzRemoteOptionVisible[id]=visible;
                                else if(enabled.Value=="0")MzRemoteOptionVisible[id]=false;
                                else if(enabled.Value=="1")MzRemoteOptionVisible[id]=true;
                            }
                        }
                    }
                }

                var support=root["support"];
                if(support!=null&&!support.IsNull){
                    var name=support["name"];if(name!=null&&!name.IsNull&&!String.IsNullOrEmpty(name.Value))MzRemoteSupportName=name.Value;
                    var link=support["link"];if(link!=null&&!link.IsNull&&!String.IsNullOrEmpty(link.Value)&&
                        (link.Value.StartsWith("https://",StringComparison.OrdinalIgnoreCase)||link.Value.StartsWith("http://",StringComparison.OrdinalIgnoreCase)))
                        MzRemoteSupportLink=link.Value;
                }

                var theme=root["theme"];
                if(theme!=null&&!theme.IsNull){
                    var accent=theme["accent"];
                    Color parsed;
                    if(accent!=null&&!accent.IsNull&&MzRemoteParseColor(accent.Value,out parsed)){
                        MzRemoteAccent=parsed;
                        MzMenuAccent=parsed;
                    }
                }
                MzRemoteConfigReady=true;
            }catch(Exception){}
        }

        public static string MzRemoteOptionName(string id,string fallback)
        {
            string value;
            return id!=null&&MzRemoteOptionNames.TryGetValue(id,out value)&&!String.IsNullOrEmpty(value)?value:fallback;
        }

        public static bool MzRemoteOptionIsVisible(string id)
        {
            bool value;
            return id==null||!MzRemoteOptionVisible.TryGetValue(id,out value)||value;
        }

        private static bool MzRemoteParseColor(string value,out Color color)
        {
            color=MzRemoteAccent;
            try{
                string s=(value??"").Trim();
                if(s.StartsWith("#"))s=s.Substring(1);
                if(s.Length!=6)return false;
                int n=Convert.ToInt32(s,16);
                color=new Color(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f,1f);
                return true;
            }catch(Exception){return false;}
        }
    }
}
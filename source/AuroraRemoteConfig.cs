using System;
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
        public static string[] MzRemoteOptionKeys=new string[64];
        public static string[] MzRemoteOptionNames=new string[64];
        public static string[] MzRemoteOptionDescriptions=new string[64];
        public static bool[] MzRemoteOptionKnown=new bool[64];
        public static int MzRemoteOptionCount;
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
            }catch(Exception){MzRemoteRequest=null;MzRemoteNextPoll=Time.realtimeSinceStartup+60f;}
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
                MzRemoteNextPoll=Time.realtimeSinceStartup+60f;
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

                MzRemoteOptionCount=0;
                var categories=root["categories"];
                if(categories!=null&&!categories.IsNull&&categories.IsArray){
                    for(int ci=0;ci<categories.Count;ci++){
                        var category=categories[ci];
                        if(category==null||category.IsNull)continue;
                        var options=category["options"];
                        if(options==null||options.IsNull||!options.IsArray)continue;
                        for(int oi=0;oi<options.Count&&MzRemoteOptionCount<MzRemoteOptionKeys.Length;oi++){
                            var option=options[oi];
                            if(option==null||option.IsNull)continue;
                            var key=option["key"];
                            if(key==null||key.IsNull||String.IsNullOrEmpty(key.Value))continue;
                            string normalized=key.Value.Trim().ToLowerInvariant();
                            if(!MzRemoteIsExistingOptionKey(normalized))continue;
                            int slot=MzRemoteOptionCount++;
                            MzRemoteOptionKeys[slot]=normalized;
                            var name=option["name"];
                            var description=option["description"];
                            MzRemoteOptionNames[slot]=name!=null&&!name.IsNull&&!String.IsNullOrEmpty(name.Value)?name.Value:"";
                            MzRemoteOptionDescriptions[slot]=description!=null&&!description.IsNull&&!String.IsNullOrEmpty(description.Value)?description.Value:"";
                            MzRemoteOptionKnown[slot]=true;
                        }
                    }
                }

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

        private static bool MzRemoteIsExistingOptionKey(string key)
        {
            switch(key){
                case "aimbot":
                case "silent":
                case "silent_aim":
                case "auto_fire":
                case "show_fov_circle":
                case "aim_target_line":
                case "esp_master":
                case "box_esp":
                case "line_esp":
                case "skeleton_esp":
                case "name_esp":
                case "health_bar":
                case "distance_esp":
                case "line_mode":
                case "esp_range":
                case "aimlag_scope":
                case "hide_autofire_anim":
                case "no_reload":
                case "rapid_fire":
                case "no_recoil":
                    return true;
                default:
                    return false;
            }
        }

        public static string MzRemoteOptionName(string key,string fallback)
        {
            if(String.IsNullOrEmpty(key))return fallback;
            string normalized=key.Trim().ToLowerInvariant();
            for(int i=0;i<MzRemoteOptionCount;i++)
                if(MzRemoteOptionKnown[i]&&MzRemoteOptionKeys[i]==normalized&&!String.IsNullOrEmpty(MzRemoteOptionNames[i]))
                    return MzRemoteOptionNames[i];
            return fallback;
        }

        public static string MzRemoteOptionDescription(string key)
        {
            if(String.IsNullOrEmpty(key))return "";
            string normalized=key.Trim().ToLowerInvariant();
            for(int i=0;i<MzRemoteOptionCount;i++)
                if(MzRemoteOptionKnown[i]&&MzRemoteOptionKeys[i]==normalized)
                    return MzRemoteOptionDescriptions[i]??"";
            return "";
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
using System;
using System.Collections.Generic;
using System.Linq;

namespace MiVol {
    // A snapshot for the setup picker. It never opens a device, loads a
    // catalogue, edits a mapping or confirms the engine's reconnect request.
    internal sealed class StudioStart {
        internal enum Route { None, Choose, Mini, Library, Generic, Ambiguous, Busy, Missing }

        internal Route Kind {get;private set;}
        internal string Port {get;private set;}
        internal string SavedPort {get;private set;}
        internal string[] Ports {get;private set;}
        internal int Count {get;private set;}
        internal int BusyCount {get;private set;}
        internal int DuplicateCount {get;private set;}
        internal int MatchCount {get;private set;}
        internal ControllerTemplate Template {get;private set;}

        StudioStart() { Port=""; }

        // Line two of interface.ini. The engine can create profile.json before
        // setup finishes. Keep the profile-based rule only for legacy installs.
        internal static bool Guided(bool hasProfile,string marker) {
            if(marker=="pending")return false;
            if(marker=="done")return true;
            return hasProfile;
        }
        internal static string Marker(bool guided) {return guided?"done":"pending";}

        static bool Named(string port) {
            return !String.IsNullOrWhiteSpace(port) && port.IndexOf('\0')<0;
        }

        // Recheck the latest enumeration on click. An empty string would ask
        // Midi.Resolve for the automatic Mini and is not an explicit input.
        internal static bool CanUse(Profile profile,string[] ports,string port) {
            return profile!=null && ports!=null && Named(port) && profile.Available(port,-1) && Midi.Resolve(port,ports)>=0;
        }

        internal static StudioStart Resolve(Profile profile,string[] ports,ControllerLibrary library,string selected=null) {
            return WithMatches(profile,ports,library==null?null:new Func<string,List<ControllerTemplate>>(library.Matches),selected);
        }

        // Dependency injection keeps tests independent of bundled/user files.
        // null = prefer the saved primary or a single safe candidate.
        // "" = the user deliberately cleared the selection; do not reselect.
        internal static StudioStart WithMatches(Profile profile,string[] ports,Func<string,List<ControllerTemplate>> matches,string selected=null) {
            if(profile==null)throw new ArgumentNullException("profile");
            var snapshot=new StudioStart();
            snapshot.SavedPort=Named(profile.CurrentPort)?profile.CurrentPort:"";
            var names=(ports??new string[0]).Where(Named).ToArray();
            snapshot.Count=names.Length;
            var options=new List<string>();
            // A library alias identifies a model, never a physical endpoint.
            // Compare port names as the MIDI resolver does, keeping numbering.
            foreach(var group in names.GroupBy(p=>p,StringComparer.OrdinalIgnoreCase)){
                int n=group.Count();
                if(!profile.Available(group.Key,-1))snapshot.BusyCount+=n;
                else if(n>1)snapshot.DuplicateCount+=n;
                else options.Add(group.Key);
            }
            snapshot.Ports=options.ToArray();
            string wanted=selected??snapshot.SavedPort;
            if(wanted==""){
                if(snapshot.Count==0)return snapshot;
                if(options.Count==0) {
                    snapshot.Kind=snapshot.DuplicateCount>0?Route.Ambiguous:Route.Busy;
                    return snapshot;
                }
                if(selected!=null || options.Count!=1 || snapshot.DuplicateCount>0){
                    snapshot.Kind=Route.Choose;
                    return snapshot;
                }
                wanted=options[0];
            }
            if(!Named(wanted)){snapshot.Kind=Route.Missing;return snapshot;}
            if(!profile.Available(wanted,-1)){snapshot.Kind=Route.Busy;return snapshot;}
            int index=Midi.Resolve(wanted,names);
            if(index<0){
                snapshot.Kind=index==Midi.Ambiguous?Route.Ambiguous:Route.Missing;
                return snapshot;
            }
            snapshot.Port=names[index];
            if(Midi.IsMini(snapshot.Port)){
                snapshot.Kind=Route.Mini;
                return snapshot;
            }
            var found=matches==null?null:matches(snapshot.Port);
            snapshot.MatchCount=found==null?0:found.Count;
            if(snapshot.MatchCount==1){
                snapshot.Kind=Route.Library;
                snapshot.Template=found[0];
            } else {
                // A unique port can still have multiple layouts. It is safe
                // to select the port, but not to apply a template on its own.
                snapshot.Kind=snapshot.MatchCount==0?Route.Generic:Route.Ambiguous;
            }
            return snapshot;
        }
    }
}

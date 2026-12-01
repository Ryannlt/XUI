using System.Collections.Generic;

namespace Xui.Features.Players
{
    // What a picked player's dropdown offers, in the P menu's order. The server checks each one per viewer and target before sending it.
    public static class RosterActions
    {
        private const string Teleport = "Teleport";
        private const string Life = "Life";
        private const string Chat = "Chat";
        private const string Remove = "Remove";

        public static List<RosterAction> All() => new()
        {
            new() { Category = Teleport, Label = "Go to", Template = "teleport me {id}", Quick = true, Help = "Teleports you to them." },
            new() { Category = Teleport, Label = "Bring", Template = "teleport {id} me", Quick = true, Help = "Teleports them to you." },
            new() { Category = Teleport, Label = "To regiment", Template = "admin toregiment {id}", Help = "Sends them to the middle of their regiment, same class first." },
            new() { Category = Teleport, Label = "Return", Template = "admin return {id}", Help = "Puts them back where they stood before XUI last teleported them." },
            new() { Category = Life, Label = "Revive", Template = "serverAdmin revive {id}", Quick = true, Help = "Brings them back where they fell." },
            new() { Category = Life, Label = "Slay", Template = "serverAdmin slay {id}", Quick = true, Help = "Kills them where they stand." },
            new() { Category = Life, Label = "Slap", Template = "serverAdmin slap {id} 20", Help = "Takes 20 health." },
            new() { Category = Life, Label = "Heal", Template = "serverAdmin slap {id} -100", Help = "Gives their health back." },
            new() { Category = Chat, Label = "Message", Template = "serverAdmin privateMessage {id} {text}", Help = "A private message only they see." },
            new() { Category = Chat, Label = "Chat mute", Template = "serverAdmin chatMute {id}", Help = "Stops their text chat until the map changes." },
            new() { Category = Chat, Label = "Chat unmute", Template = "serverAdmin chatUnmute {id}", Help = "Lifts their text chat mute." },
            new() { Category = Chat, Label = "Voice mute", Template = "serverAdmin voipMute {id}", Help = "Stops their voice chat for everyone until the map changes." },
            new() { Category = Chat, Label = "Voice unmute", Template = "serverAdmin voipUnmute {id}", Help = "Lifts their voice chat mute." },
            new() { Category = Remove, Label = "Kick", Template = "serverAdmin kick {id}", Confirm = true, Help = "Removes them from the server. They can rejoin. Press twice." },
            new() { Category = Remove, Label = "Ban", Template = "serverAdmin ban {id}", Confirm = true, Help = "Bans them from the server. Press twice." },
            new() { Category = Remove, Label = "Reset team damage", Template = "serverAdmin resetFriendlyFireDamage {id}", Help = "Forgets their friendly fire damage, so the limit starts over." },
        };
    }
}

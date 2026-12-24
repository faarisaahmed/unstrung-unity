using System.Collections.Generic;

namespace Unstrung
{
    public static class Shops
    {
        public static readonly ShopDef Bobbin = new ShopDef { title = "Mother Bobbin's Notions", keeper = "bobbin", wares = new List<Ware> {
            new Ware { key = "bobbin_lantern", name = "Glowwick Lantern", price = 180, icon = "item/lantern", give = "{\"item\": \"ability\", \"id\": \"lantern\"}", desc = "A wick that never quite goes out. You'll want it below the Catacombs, dear. Trust me. I've seen what lives down there. Well, I haven't. That's the point.", cond = s => !s.Can("lantern") },
            new Ware { key = "bobbin_wayfinder", name = "Wayfinder", price = 60, icon = "knot/wayfinder", give = "{\"item\": \"knot\", \"id\": \"wayfinder\"}", desc = "It tugs, faintly, toward anything lost. Marks small lost things on your map, in every room you have already walked." },
            new Ware { key = "bobbin_glintmagnet", name = "Glint Magnet", price = 120, icon = "knot/glintmagnet", give = "{\"item\": \"knot\", \"id\": \"glintmagnet\"}", desc = "Loose Glints come rolling to you. Like family at supper time." },
            new Ware { key = "bobbin_threadcatcher", name = "Thread Catcher", price = 150, icon = "knot/threadcatcher", give = "{\"item\": \"knot\", \"id\": \"threadcatcher\"}", desc = "Every Bonk winds up a little more Spin. Waste not." },
            new Ware { key = "bobbin_swiftknot", name = "Swift Knot", price = 200, icon = "knot/swiftknot", give = "{\"item\": \"knot\", \"id\": \"swiftknot\"}", desc = "Roll faster. Not in my shop, though." },
            new Ware { key = "bobbin_longthread", name = "Long Thread", price = 380, icon = "knot/longthread", give = "{\"item\": \"knot\", \"id\": \"longthread\"}", desc = "Your Bonk reaches further. Good manners for a head-butter: keep them at a distance." },
            new Ware { key = "bobbin_stoneshell", name = "Stone Shell", price = 450, icon = "knot/stoneshell", give = "{\"item\": \"knot\", \"id\": \"stoneshell\"}", desc = "One more Coat of lacquer. I'd paint you ten if I had the pots." },
            new Ware { key = "bobbin_bearing", name = "Brass Bearing", price = 650, icon = "item/bearing", give = "{\"item\": \"bearing\"}", desc = "Oiled and true. Fit it inside you and you'll hold far more Spin. Don't ask me how. I just sell them." },
            new Ware { key = "bobbin_notch1", name = "Length of String", price = 400, icon = "item/notch", give = "{\"item\": \"notch\"}", desc = "A longer thread means room for one more Knot. Everyone needs a spare." },
            new Ware { key = "bobbin_notch2", name = "Length of String", price = 900, icon = "item/notch", give = "{\"item\": \"notch\"}", desc = "My last length. My mother's. Wear it in good health.", cond = s => s.Has("bought_bobbin_notch1") },
        } };
        public static readonly ShopDef Gossamer = new ShopDef { title = "The Moth Ferries", keeper = "gossamer", wares = new List<Ware> {
            new Ware { key = "gossamer_pass", name = "Ferry Pass", price = 250, icon = "item/key", give = "{\"item\": \"key\", \"id\": \"ferryPass\"}", desc = "A moth-wing token. Show it at any Moth Ferry you have found, and a moth will carry you to any other.", cond = s => !s.Holds("ferryPass") },
        } };
    }
}

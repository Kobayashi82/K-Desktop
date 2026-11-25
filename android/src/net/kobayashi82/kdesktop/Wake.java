package net.kobayashi82.kdesktop;

import android.content.Context;
import android.net.ConnectivityManager;
import android.net.LinkAddress;
import android.net.LinkProperties;
import android.net.Network;
import android.net.NetworkCapabilities;
import android.net.Uri;
import android.os.Build;
import android.webkit.CookieManager;

import org.json.JSONObject;

import java.io.OutputStream;
import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.HttpURLConnection;
import java.net.Inet4Address;
import java.net.InetAddress;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;

/**
 * Waking a PC that is off, every way at once: the magic packet on the phone's network (UDP, ports 9 and 7, to the PC's
 * broadcast and to everyone), «Encender mediante URL» if the PC has it (from anywhere: a Raspberry of the house…), and
 * another of the saved PCs that is on, which sends the packet from inside the house. Blocks: call it off the UI thread.
 */
final class Wake {
    private Wake() {
    }

    /** What was done: {packets, url: "204" | "HTTP 401" | error | null, via: name of the PC that helped | null}. */
    static JSONObject send(Context context, Pcs.Pc pc, List<Pcs.Pc> others) {
        JSONObject result = new JSONObject();
        try {
            result.put("packets", packets(context, pc));
            result.put("url", pc.wakeUrl == null ? JSONObject.NULL : url(pc));
            String via = viaOther(pc, others);
            result.put("via", via == null ? JSONObject.NULL : via);
        } catch (Exception ignored) {
        }
        return result;
    }

    private static byte[] magic(String mac) {
        String hex = mac.replaceAll("[^0-9A-Fa-f]", "");
        if (hex.length() != 12) return null;
        byte[] packet = new byte[6 + 16 * 6];
        for (int i = 0; i < 6; i++) packet[i] = (byte) 0xff;
        for (int i = 0; i < 6; i++) {
            byte b = (byte) Integer.parseInt(hex.substring(i * 2, i * 2 + 2), 16);
            for (int r = 0; r < 16; r++) packet[6 + r * 6 + i] = b;
        }
        return packet;
    }

    /** A network of the phone the packet can leave by (null: the default one) and its broadcast (null if unknown). */
    private static final class Lan {
        final Network network;
        final String broadcast;

        Lan(Network network, String broadcast) {
            this.network = network;
            this.broadcast = broadcast;
        }
    }

    /**
     * The phone's Wi-Fi and Ethernet, never a VPN, each with the broadcast of its IPv4 network. With a VPN on (WireGuard,
     * an ad blocker…) the default route can be the tunnel, which swallows the packet: bound to the Wi-Fi it goes out to
     * the house. Empty when there is none (mobile data): then the default route, as always.
     */
    @SuppressWarnings("deprecation")
    private static List<Lan> lans(Context context) {
        List<Lan> found = new ArrayList<>();
        if (Build.VERSION.SDK_INT < 22) return found;
        try {
            ConnectivityManager cm = (ConnectivityManager) context.getSystemService(Context.CONNECTIVITY_SERVICE);
            if (cm == null) return found;
            for (Network network : cm.getAllNetworks()) {
                NetworkCapabilities caps = cm.getNetworkCapabilities(network);
                if (caps == null || caps.hasTransport(NetworkCapabilities.TRANSPORT_VPN)) continue;
                if (!caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI) && !caps.hasTransport(NetworkCapabilities.TRANSPORT_ETHERNET)) continue;
                String broadcast = null;
                LinkProperties link = cm.getLinkProperties(network);
                if (link != null) {
                    for (LinkAddress address : link.getLinkAddresses()) {
                        if (!(address.getAddress() instanceof Inet4Address)) continue;
                        byte[] ip = address.getAddress().getAddress();
                        int prefix = address.getPrefixLength();
                        if (prefix <= 0 || prefix >= 31) continue;
                        int value = ((ip[0] & 0xff) << 24) | ((ip[1] & 0xff) << 16) | ((ip[2] & 0xff) << 8) | (ip[3] & 0xff);
                        int all = value | (-1 >>> prefix);
                        broadcast = ((all >>> 24) & 0xff) + "." + ((all >>> 16) & 0xff) + "." + ((all >>> 8) & 0xff) + "." + (all & 0xff);
                        break;
                    }
                }
                found.add(new Lan(network, broadcast));
            }
        } catch (Exception ignored) {
        }
        return found;
    }

    /**
     * The magic packet of every card of the PC, by each Wi-Fi or Ethernet of the phone: to the PC's broadcast, to the
     * broadcast of the phone's network (the same house with another router setting) and to 255.255.255.255. How many
     * were sent.
     */
    private static int packets(Context context, Pcs.Pc pc) {
        int sent = 0;
        List<Lan> lans = lans(context);
        if (lans.isEmpty()) lans.add(new Lan(null, null));
        for (Lan lan : lans) {
            try (DatagramSocket socket = new DatagramSocket()) {
                socket.setBroadcast(true);
                if (lan.network != null) lan.network.bindSocket(socket);
                for (int i = 0; i < pc.adapters.length(); i++) {
                    JSONObject adapter = pc.adapters.optJSONObject(i);
                    if (adapter == null) continue;
                    byte[] packet = magic(adapter.optString("mac"));
                    if (packet == null) continue;
                    List<String> targets = new ArrayList<>();
                    for (String target : new String[] { adapter.optString("broadcast"), lan.broadcast, "255.255.255.255" }) {
                        if (target != null && !target.isEmpty() && !targets.contains(target)) targets.add(target);
                    }
                    for (String target : targets) {
                        for (int port : new int[] { 9, 7 }) {
                            try {
                                InetAddress to = InetAddress.getByName(target);
                                // Three times: it is UDP, one can get lost.
                                for (int n = 0; n < 3; n++) socket.send(new DatagramPacket(packet, packet.length, to, port));
                                sent++;
                            } catch (Exception ignored) {
                                // Not on that network (away from home): the other ways are for that.
                            }
                        }
                    }
                }
            } catch (Exception ignored) {
                // That network can't be used (it went away just now): the others still try.
            }
        }
        return sent;
    }

    /** «Encender mediante URL»: its method, body and header; {mac} becomes the PC's MAC. The answer's code or the error. */
    private static String url(Pcs.Pc pc) {
        JSONObject w = pc.wakeUrl;
        String mac = pc.mac();
        HttpURLConnection c = null;
        try {
            String address = w.optString("url").replace("{mac}", Uri.encode(mac));
            c = (HttpURLConnection) new URL(address).openConnection();
            c.setConnectTimeout(8000);
            c.setReadTimeout(8000);
            String method = "GET".equalsIgnoreCase(w.optString("method")) ? "GET" : "POST";
            c.setRequestMethod(method);
            String header = w.optString("header");
            if (!header.isEmpty() && !w.isNull("value")) c.setRequestProperty(header, w.optString("value"));
            String body = w.optString("body");
            if ("POST".equals(method)) {
                byte[] bytes = body.replace("{mac}", mac).getBytes(StandardCharsets.UTF_8);
                c.setDoOutput(true);
                c.setRequestProperty("Content-Type", body.trim().startsWith("{") ? "application/json" : "text/plain; charset=utf-8");
                c.setFixedLengthStreamingMode(bytes.length);
                try (OutputStream out = c.getOutputStream()) {
                    out.write(bytes);
                }
            }
            int code = c.getResponseCode();
            return code >= 200 && code < 300 ? String.valueOf(code) : "HTTP " + code;
        } catch (Exception e) {
            return String.valueOf(e.getMessage());
        } finally {
            if (c != null) c.disconnect();
        }
    }

    /** Another saved PC that answers now sends the packet from its network (api/wake). Its name, or null. */
    private static String viaOther(Pcs.Pc pc, List<Pcs.Pc> others) {
        JSONObject first = pc.adapters.optJSONObject(0);
        if (first == null) return null;
        for (Pcs.Pc other : others) {
            if (other.id.equals(pc.id) || other.token.isEmpty()) continue;
            String address = Addresses.pick(other.candidates(), other);
            if (address == null) continue;
            HttpURLConnection c = null;
            try {
                c = (HttpURLConnection) new URL(address + "api/wake").openConnection();
                c.setConnectTimeout(4000);
                c.setReadTimeout(6000);
                c.setRequestMethod("POST");
                c.setRequestProperty("X-KD", "1");
                c.setRequestProperty("Content-Type", "application/json");
                c.setRequestProperty("Authorization", "Bearer " + other.token);
                String cookie = CookieManager.getInstance().getCookie(address);
                if (cookie != null) c.setRequestProperty("Cookie", cookie);
                byte[] body = new JSONObject().put("mac", first.optString("mac")).put("broadcast", first.optString("broadcast"))
                        .toString().getBytes(StandardCharsets.UTF_8);
                c.setDoOutput(true);
                c.setFixedLengthStreamingMode(body.length);
                try (OutputStream out = c.getOutputStream()) {
                    out.write(body);
                }
                if (c.getResponseCode() == 200) return other.name;
            } catch (Exception ignored) {
            } finally {
                if (c != null) c.disconnect();
            }
        }
        return null;
    }
}

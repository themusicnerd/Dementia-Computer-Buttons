using System.Net;
using System.Security.Cryptography;
using System.Text;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DementiaComputerButtons.Infrastructure;

public sealed class TouchPanelWebService(
    IConfigurationService configuration,
    IButtonActionService actions,
    PanelLightingService lighting,
    IVolumeService volume,
    IAudioRoutingService audioRouting,
    ILoggingService logging) : ITouchPanelWebService
{
    private WebApplication? _application;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public bool IsRunning => _application is not null;
    public string PanelUrl => $"http://{Dns.GetHostName()}:{configuration.Current.WebPanel.Port}/#token={configuration.Current.WebPanel.AccessToken}";

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_application is not null || !configuration.Current.WebPanel.Enabled) return;
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.ConfigureKestrel(server => server.ListenAnyIP(configuration.Current.WebPanel.Port));
            var app = builder.Build();
            app.MapGet("/", () => Results.Content(PanelHtml, "text/html; charset=utf-8"));
            app.MapGet("/api/state", (HttpRequest request) => IsAuthorised(request)
                ? Results.Json(new { ready = true, longPressMilliseconds = configuration.Current.Controller.LongPressMilliseconds,
                    labels = CurrentLabels(), audio = CurrentAudioState(),
                    lights = LightState(lighting.CurrentLightStates) })
                : Results.Unauthorized());
            app.MapPost("/api/button/{button}/{gesture}", async (HttpRequest request, string button, string gesture) =>
            {
                if (!IsAuthorised(request)) return Results.Unauthorized();
                button = button.ToUpperInvariant();
                gesture = gesture.ToUpperInvariant();
                if (!AllowedButtons.Contains(button) || gesture is not ("DOWN" or "UP" or "LONG")) return Results.BadRequest();
                await actions.HandleAsync(new ButtonEvent(button, gesture, Environment.TickCount64), request.HttpContext.RequestAborted);
                logging.Information("touch_panel_button", $"button={button}; gesture={gesture}");
                return Results.Ok();
            });
            await app.StartAsync(cancellationToken).ConfigureAwait(false);
            _application = app;
            logging.Information("touch_panel_started", $"port={configuration.Current.WebPanel.Port}");
        }
        catch (Exception exception)
        {
            logging.Error("touch_panel_start_failed", exception, exception.Message);
        }
        finally { _gate.Release(); }
    }

    public async Task RestartAsync(CancellationToken cancellationToken = default)
    {
        await StopAsync(cancellationToken).ConfigureAwait(false);
        await StartAsync(cancellationToken).ConfigureAwait(false);
    }

    private bool IsAuthorised(HttpRequest request)
    {
        var supplied = request.Headers.Authorization.ToString();
        if (!supplied.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return false;
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuration.Current.WebPanel.AccessToken));
        var actualHash = SHA256.HashData(Encoding.UTF8.GetBytes(supplied[7..].Trim()));
        return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
    }

    private object CurrentAudioState()
    {
        var headphones = audioRouting.IsAvailable && audioRouting.SpeakersMuted;
        var settings = configuration.Current.AudioRouting;
        var mode = headphones ? "Headphones" : "Speakers";
        var device = headphones ? settings.HeadphoneDeviceName : settings.SpeakerDeviceName;
        return new
        {
            mode,
            device = string.IsNullOrWhiteSpace(device) ? mode : device,
            volume = (int)Math.Round(volume.CurrentVolumePercent),
            muted = volume.IsMuted
        };
    }

    private Dictionary<string, string> CurrentLabels()
    {
        var labels = new Dictionary<string, string>(configuration.Current.WebPanel.ButtonLabels,
            StringComparer.OrdinalIgnoreCase);
        labels["PANEL_8"] = audioRouting.IsAvailable && audioRouting.SpeakersMuted
            ? configuration.Current.WebPanel.SwitchToSpeakersLabel
            : configuration.Current.WebPanel.SwitchToHeadphonesLabel;
        return labels;
    }

    private async Task StopAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_application is null) return;
            await _application.StopAsync(cancellationToken).ConfigureAwait(false);
            await _application.DisposeAsync().ConfigureAwait(false);
            _application = null;
        }
        finally { _gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try { await StopAsync(timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) { }
        _gate.Dispose();
    }

    private static readonly HashSet<string> AllowedButtons =
        ["PANEL_1", "PANEL_2", "PANEL_3", "PANEL_4", "PANEL_5", "PANEL_6", "PANEL_7", "PANEL_8"];

    private static Dictionary<string, bool> LightState(IReadOnlyList<bool> states) => new()
    {
        ["PANEL_1"] = states.Count > 0 && states[0],
        ["PANEL_2"] = states.Count > 1 && states[1],
        ["PANEL_5"] = states.Count > 2 && states[2],
        ["PANEL_6"] = states.Count > 3 && states[3],
        ["PANEL_7"] = states.Count > 4 && states[4],
        ["PANEL_8"] = states.Count > 5 && states[5]
    };

    private const string PanelHtml = """
<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,user-scalable=no">
<title>Button Panel</title><style>
html,body{height:100%;margin:0;background:#101820;color:#fff;font-family:Arial,sans-serif;overflow:hidden;touch-action:none}
.wrap{height:100%;box-sizing:border-box;padding:3vh 3vw;display:flex;flex-direction:column}
.grid{flex:1;display:grid;grid-template-columns:1fr 1fr 1fr;grid-template-rows:1fr 1fr 1fr;gap:2vh 2vw}.button,.gap{border-radius:3vh;border:0;font-size:3.5vh;font-weight:bold;box-shadow:0 .7vh 1.2vh #0008;user-select:none;-webkit-user-select:none}
.button:active,.button.pressed{transform:translateY(.5vh);filter:brightness(1.25)}.button.active{outline:.8vh solid #ffff80;box-shadow:0 0 2vh #ffff80}.white{background:#fff;color:#16202a}.blue{background:#1976d2;color:#fff}.yellow{background:#fbc02d;color:#17202a}.red{background:#d32f2f;color:#fff}.gap{box-shadow:none}
.audio{border-radius:3vh;background:#1d2b36;box-shadow:inset 0 0 0 .3vh #ffffff30;display:flex;flex-direction:column;align-items:center;justify-content:center;text-align:center;padding:1vh}.audio-mode{font-size:3.2vh;font-weight:bold}.audio-device{font-size:1.8vh;color:#b8cad6;max-width:90%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.audio-level{font-size:5vh;font-weight:bold;margin:.5vh}.audio-bar{height:1.2vh;width:75%;background:#ffffff25;border-radius:1vh;overflow:hidden}.audio-bar i{display:block;height:100%;width:0;background:#62d889}.status{text-align:center;height:2vh;margin-top:.3vh;color:#a9c5d8;font-size:1.6vh}</style></head><body><div class="wrap"><div class="grid">
<button class="button white" data-button="PANEL_1">−<br>VOLUME</button><button class="button white" data-button="PANEL_8">HEADPHONES</button><button class="button white" data-button="PANEL_2">+<br>VOLUME</button>
<button class="button blue" data-button="PANEL_6">VIDEO</button><div class="audio"><div class="audio-mode" id="audioMode">AUDIO</div><div class="audio-device" id="audioDevice"></div><div class="audio-level" id="audioLevel">--%</div><div class="audio-bar"><i id="audioBar"></i></div></div><button class="button blue" data-button="PANEL_5">YOUTUBE</button>
<button class="button yellow" data-button="PANEL_4">CONTACT 2</button><button class="button red" data-button="PANEL_7">STOP</button><button class="button yellow" data-button="PANEL_3">CONTACT 1</button>
</div><div class="status" id="status">CONNECTING</div></div><script>
(function(){var token=(location.hash.match(/(?:^#|&)token=([^&]+)/)||[])[1];token=token?decodeURIComponent(token):'';var status=document.getElementById('status'),hold=1500;
function api(path,done){var request=new XMLHttpRequest();request.open(path.indexOf('/button/')>=0?'POST':'GET',path,true);request.setRequestHeader('Authorization','Bearer '+token);request.onreadystatechange=function(){if(request.readyState!==4)return;if(request.status>=200&&request.status<300){var value={};try{value=JSON.parse(request.responseText||'{}');}catch(e){}done(true,value);}else done(false,{});};request.send();}
function loadState(){api('/api/state',function(ok,s){if(!ok){status.textContent=token?'NOT AUTHORISED':'ACCESS LINK REQUIRED';return;}hold=s.longPressMilliseconds||1500;var all=document.querySelectorAll('[data-button]');for(var j=0;j<all.length;j++){var key=all[j].getAttribute('data-button');all[j].textContent=s.labels&&s.labels[key]?s.labels[key]:key;var lit=s.lights&&s.lights[key];var classes=all[j].className.replace(' active','');all[j].className=classes+(lit?' active':'');}var a=s.audio||{},level=Math.max(0,Math.min(100,a.volume||0));document.getElementById('audioMode').textContent=a.muted?'MUTED':(a.mode||'AUDIO');document.getElementById('audioDevice').textContent=a.device||'';document.getElementById('audioLevel').textContent=level+'%';document.getElementById('audioBar').style.width=level+'%';status.textContent='';});}loadState();setInterval(loadState,1000);
function send(b,g){api('/api/button/'+b+'/'+g,function(ok){if(!ok)status.textContent='CONNECTION LOST';});}
var buttons=document.querySelectorAll('[data-button]');for(var i=0;i<buttons.length;i++)(function(el){var timer,longSent=false,down=false,b=el.getAttribute('data-button');
function start(e){if(down)return;down=true;longSent=false;el.className+=' pressed';send(b,'DOWN');timer=setTimeout(function(){longSent=true;send(b,'LONG');},hold);if(e.preventDefault)e.preventDefault();}
function end(e){if(!down)return;down=false;clearTimeout(timer);el.className=el.className.replace(' pressed','');send(b,'UP');if(e.preventDefault)e.preventDefault();}
el.addEventListener('touchstart',start,false);el.addEventListener('touchend',end,false);el.addEventListener('touchcancel',end,false);el.addEventListener('mousedown',start,false);el.addEventListener('mouseup',end,false);el.addEventListener('mouseleave',end,false);})(buttons[i]);})();
</script></body></html>
""";
}

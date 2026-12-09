using System;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace Walogamejam.Network
{
    /// <summary>Turns service / session exceptions into short messages for the player.</summary>
    public static class SessionErrorMessages
    {
        const string NoInternet = "Unity servislerine ulaşılamadı. İnternet bağlantını kontrol et.";

        public static string ForHost(Exception e) => Describe(e, joining: false);
        public static string ForJoin(Exception e) => Describe(e, joining: true);

        static string Describe(Exception e, bool joining)
        {
            switch (e)
            {
                case ServicesInitializationException:
                    return "Unity servisleri başlatılamadı. İnternet bağlantını ve projenin Unity Cloud bağlantısını kontrol et.";
                case SessionException se:
                    return FromSession(se, joining);
                case AuthenticationException:
                    return "Giriş yapılamadı (anonim giriş). İnternet bağlantını kontrol et; sorun sürerse Unity Cloud'da Authentication açık mı bak.";
                case RequestFailedException rf:
                    return FromRequest(rf);
                case OperationCanceledException:
                    return "İşlem iptal edildi.";
                default:
                    return $"Beklenmeyen hata: {e.Message}";
            }
        }

        static string FromSession(SessionException e, bool joining)
        {
            if (e.InnerException is RequestFailedException inner && IsConnectivity(inner.ErrorCode))
                return NoInternet;

            var msg = e.Message ?? string.Empty;
            switch (e.Error)
            {
                case SessionError.SessionNotFound:
                case SessionError.SessionDeleted:
                case SessionError.InvalidSessionIdentifier:
                    return "Bu kodla oda bulunamadı. Kodu kontrol et; host oyundan çıkmış olabilir.";
                case SessionError.RateLimitExceeded:
                    return "Çok fazla deneme yapıldı. Birkaç saniye bekleyip tekrar dene.";
                case SessionError.NotAuthorized:
                    return "Unity servis girişi geçersiz. Oyunu yeniden başlatıp tekrar dene.";
                case SessionError.NetworkManagerStartFailed:
                case SessionError.NetworkSetupFailed:
                    return joining
                        ? "Oda bulundu ama host'a bağlanılamadı. Host hâlâ oyunda mı? İnternet bağlantını kontrol et."
                        : "Oda açıldı ama ağ başlatılamadı. İnternet bağlantını kontrol edip tekrar dene.";
            }

            if (msg.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Oda dolu (en fazla 4 oyuncu).";
            if (joining && msg.IndexOf("code", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Kod geçersiz. Kodu kontrol edip tekrar dene.";
            return (joining ? "Odaya katılınamadı: " : "Oda açılamadı: ") + msg;
        }

        static string FromRequest(RequestFailedException e)
        {
            if (IsConnectivity(e.ErrorCode))
                return NoInternet;
            switch (e.ErrorCode)
            {
                case CommonErrorCodes.TooManyRequests:
                    return "Çok fazla deneme yapıldı. Birkaç saniye bekleyip tekrar dene.";
                case CommonErrorCodes.Forbidden:
                case CommonErrorCodes.ProjectPolicyAccessDenied:
                    return "Unity servisi bu projede erişime kapalı. Unity Cloud'da Relay/Lobby servislerinin açık olduğunu kontrol et.";
                default:
                    return $"Servis hatası ({e.ErrorCode}): {e.Message}";
            }
        }

        static bool IsConnectivity(int code) =>
            code == CommonErrorCodes.TransportError ||
            code == CommonErrorCodes.Timeout ||
            code == CommonErrorCodes.ServiceUnavailable;
    }
}

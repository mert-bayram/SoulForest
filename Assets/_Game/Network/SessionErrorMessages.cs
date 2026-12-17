using System;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace SoulForest.Network
{
    /// <summary>Turns service / session exceptions into short messages for the player.</summary>
    public static class SessionErrorMessages
    {
        static string NoInternet => L10n.T("Unity servislerine ulaşılamadı. İnternet bağlantını kontrol et.");

        static string RateLimited => L10n.T("Lobi servisine kısa sürede çok fazla istek gitti. Birkaç saniye bekleyip tekrar dene.");

        public static string ForHost(Exception e) => Describe(e, joining: false);

        /// <summary>Lobby actions after joining (ready, settings, start, list). `action` is e.g. "Maç başlatılamadı".</summary>
        public static string ForLobby(Exception e, string action)
        {
            if (GameSession.IsRateLimited(e)) return $"{action}: {RateLimited}";
            for (var inner = e; inner != null; inner = inner.InnerException)
                if (inner is RequestFailedException rf && IsConnectivity(rf.ErrorCode)) return $"{action}: {NoInternet}";
            switch (e)
            {
                case OperationCanceledException:
                    return L10n.F("{0}: işlem iptal edildi.", action);
                case SessionException se:
                    switch (se.Error)
                    {
                        case SessionError.SessionNotFound:
                        case SessionError.SessionDeleted:
                            return L10n.F("{0}: oda artık yok; host oyundan çıkmış olabilir.", action);
                        case SessionError.NotAuthorized:
                        case SessionError.Forbidden:
                            return L10n.F("{0}: bu işlem için yetkin yok (yalnız host yapabilir).", action);
                        case SessionError.OutOfSyncSession:
                            return L10n.F("{0}: lobi bilgisi eskidi. Tekrar dene.", action);
                    }
                    return L10n.F("{0}: lobi servisi isteği reddetti. Tekrar dene.", action);
                case RequestFailedException:
                    return L10n.F("{0}: Unity servisi isteği reddetti. Tekrar dene.", action);
                case InvalidOperationException:
                    return L10n.F("{0}: sahne yüklemesi başlatılamadı. Tekrar dene.", action);
                default:
                    return L10n.F("{0}: beklenmeyen bir hata oluştu. Tekrar dene.", action);
            }
        }
        public static string ForJoin(Exception e) => Describe(e, joining: true);

        static string Describe(Exception e, bool joining)
        {
            switch (e)
            {
                case ServicesInitializationException:
                    return L10n.T("Unity servisleri başlatılamadı. İnternet bağlantını ve projenin Unity Cloud bağlantısını kontrol et.");
                case SessionException se:
                    return FromSession(se, joining);
                case AuthenticationException:
                    return L10n.T("Giriş yapılamadı (anonim giriş). İnternet bağlantını kontrol et; sorun sürerse Unity Cloud'da Authentication açık mı bak.");
                case RequestFailedException rf:
                    return FromRequest(rf);
                case OperationCanceledException:
                    return L10n.T("İşlem iptal edildi.");
                default:
                    return L10n.F("Beklenmeyen hata: {0}", e.Message);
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
                    return L10n.T("Bu kodla oda bulunamadı. Kodu kontrol et; host oyundan çıkmış olabilir.");
                case SessionError.RateLimitExceeded:
                    return RateLimited;
                case SessionError.NotAuthorized:
                    return L10n.T("Unity servis girişi geçersiz. Oyunu yeniden başlatıp tekrar dene.");
                case SessionError.NetworkManagerStartFailed:
                case SessionError.NetworkSetupFailed:
                    return joining
                        ? L10n.T("Oda bulundu ama host'a bağlanılamadı. Host hâlâ oyunda mı? İnternet bağlantını kontrol et.")
                        : L10n.T("Oda açıldı ama ağ başlatılamadı. İnternet bağlantını kontrol edip tekrar dene.");
            }

            if (msg.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0)
                return L10n.T("Oda dolu (en fazla 4 oyuncu).");
            if (joining && msg.IndexOf("code", StringComparison.OrdinalIgnoreCase) >= 0)
                return L10n.T("Kod geçersiz. Kodu kontrol edip tekrar dene.");
            return (joining ? L10n.T("Odaya katılınamadı: ") : L10n.T("Oda açılamadı: ")) + msg;
        }

        static string FromRequest(RequestFailedException e)
        {
            if (IsConnectivity(e.ErrorCode))
                return NoInternet;
            switch (e.ErrorCode)
            {
                case CommonErrorCodes.TooManyRequests:
                    return RateLimited;
                case CommonErrorCodes.Forbidden:
                case CommonErrorCodes.ProjectPolicyAccessDenied:
                    return L10n.T("Unity servisi bu projede erişime kapalı. Unity Cloud'da Relay/Lobby servislerinin açık olduğunu kontrol et.");
                default:
                    return L10n.F("Servis hatası ({0}): {1}", e.ErrorCode, e.Message);
            }
        }

        static bool IsConnectivity(int code) =>
            code == CommonErrorCodes.TransportError ||
            code == CommonErrorCodes.Timeout ||
            code == CommonErrorCodes.ServiceUnavailable;
    }
}

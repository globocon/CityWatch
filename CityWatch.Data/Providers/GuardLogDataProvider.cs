using CityWatch.Data.Enums;
using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using CityWatch.Data.Models.DTO;
using CityWatch.Data.Services;
using Dropbox.Api.Files;
using Dropbox.Api.Users;
using iText.Commons.Actions.Contexts;
using iText.Kernel.Crypto.Securityhandler;
using iText.Layout.Element;
using iText.StyledXmlParser.Css.Resolve.Shorthand.Impl;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;
using System.Xml.Linq;
using static Dropbox.Api.Files.SearchMatchType;
using static Dropbox.Api.Files.WriteMode;
using static Dropbox.Api.Sharing.ListFileMembersIndividualResult;
using static Dropbox.Api.Team.GroupSelector;
using static Dropbox.Api.TeamLog.EventCategory;
using static Dropbox.Api.TeamLog.TimeUnit;
using static iText.IO.Util.IntHashtable;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace CityWatch.Data.Providers
{
    public interface IGuardLogDataProvider
    {
        List<GuardLog> GetGuardLogs(int logBookId, DateTime logDate);
        List<GuardLog> GetGuardLogsOfLogBook(int logBookId);
        List<GuardLog> GetGuardLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate, bool excludeSystemLogs);
        GuardLog GetLatestGuardLog(int clientSiteId, int guardId);
        void SaveGuardLog(GuardLog guardLog);
        int SaveGuardLogAndReturnId(GuardLog guardLog);
        int LinkGuardLogIds(int GuardLogId, int LinkGuardLogId);
        List<GuardLogsLinked> GetLinkGuardLogIds(int LogId);
        void DeleteGuardLog(int id);
        //logBookId delete for radio checklist-start
        void DeleteClientSiteRadioCheckActivityStatusForLogBookEntry(int id);
        void DeleteClientSiteRadioCheckActivityStatusForKeyVehicleEntry(int id);
        void SignOffClientSiteRadioCheckActivityStatusForLogBookEntry(int GuardId, int ClientSiteId);

        //logBookId delete for radio checklist-end
        List<KeyVehicleLog> GetOpenKeyVehicleLogsByVehicleRego(string vehicleRego);
        List<KeyVehicleLog> GetKeyVehicleLogs(int logBookId);
        List<KeyVehicleLog> GetKeyVehicleLogs(int[] clientSiteIds, DateTime logFromDate, DateTime logToDate);
        List<KeyValuePair<DateTime, int>> GetKeyVehicleLogDailyEntryCounts(int clientSiteId, DateTime logFromDate, DateTime logToDate);
        List<KeyVehicleLog> GetKeyVehicleLogsWithPOI(int[] clientSiteIds, int[] personOfInterestIds, DateTime logFromDate, DateTime logToDate);
        KeyVehicleLog GetKeyVehicleLogById(int id);
        KeyVehcileLogField GetIndividualType(int PersonType);
        List<KeyVehicleLog> GetKeyVehicleLogByIds(int[] ids);
        List<KeyVehicleLog> GetPOIAlert(string companyname, string individualname, int individualtype);
        void SaveDocketSerialNo(int id, string serialNo);
        void SaveKeyVehicleLog(KeyVehicleLog keyVehicleLog);
        void DeleteKeyVehicleLog(int id);
        void KeyVehicleLogQuickExit(int id, DateTime? ExitTimeLocal);
        List<PatrolCarLog> GetPatrolCarLogs(int logBookId);
        List<PatrolCarLog> GetPatrolCarLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate);
        void SavePatrolCarLog(PatrolCarLog patrolCarLog);
        void SavePatrolCarLogs(IEnumerable<PatrolCarLog> patrolCarLogs);
        List<ClientSiteCustomField> GetClientSiteCustomFields();
        List<ClientSiteCustomField> GetCustomFieldsByClientSiteId(int clientSiteId);
        int SaveClientSiteCustomFields(ClientSiteCustomField clientSiteCustomField);
        void DeleteClientSiteCustomFields(int id);
        List<CustomFieldLog> GetCustomFieldLogs(int logBookId);
        List<CustomFieldLog> GetCustomFieldLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate);
        void SaveCustomFieldLogs(List<CustomFieldLog> customFieldLogs);
        void SaveCustomFieldLog(CustomFieldLog customFieldLog);
        void EnsureCustomFieldLogsExist(int clientSiteLogBookId, int clientSiteId);
        List<string> GetVehicleRegos(string regoStart = null);
        List<string> GetVehicleRegosForKVL(string regoStart = null);
        List<string> SearchVehicleRegos(string searchTerm, int maxResults);
        List<KeyVehicleLogVisitorProfileRow> GetKeyVehicleLogVisitorProfilesPage(string truckRego, string poi, string searchTerm,
            string sortBy, bool sortDescending, int start, int length, out int totalCount, out int filteredCount);
        List<string> GetClientSiteSearch(string clientSiteNew = null);
        List<string> GetCompanyNames(string companyNameStart);
        List<string> GetSenderNames(string senderNameStart);
        KeyVehicleLogProfile GetKeyVehicleLogVisitorProfile(string truckRego);
        List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetails(string truckRego);
        List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetailsWithIndividualType(int individualtype);
        List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetails(string truckRego, string personName);
        KeyVehicleLogVisitorPersonalDetail GetKeyVehicleLogProfileWithPersonalDetails(int id);
        int SaveKeyVehicleLogProfileWithPersonalDetail(KeyVehicleLogVisitorPersonalDetail keyVehicleLogProfile);
        int SaveKeyVehicleLogVisitorPersonalDetail(KeyVehicleLogVisitorPersonalDetail keyVehicleLogVisitorPersonalDetail);
        void SaveKeyVehicleLogProfileNotes(string truckRego, string notes);
        void DeleteKeyVehicleLogPersonalDetails(int id);
        List<KeyVehcileLogField> GetKeyVehicleLogFields(bool includeDeleted = false);
        List<KeyVehcileLogField> GetKeyVehicleLogFieldsByType(KvlFieldType type);
        void SaveKeyVehicleLogField(KeyVehcileLogField field);
        void DeleteKeyVehicleLogField(int id);
        List<KeyVehicleLogAuditHistory> GetAuditHistory(int id);
        void SaveKeyVehicleLogAuditHistory(KeyVehicleLogAuditHistory keyVehicleLogAuditHistory);
        void SaveClientSiteDuress(int clientSiteId, int guardId, string gpsCoordinates, string enabledAddress, GuardLog tmzdata, int linkedDuressParentSiteId, int isLinkedDuressParentSite);
        ClientSiteDuress GetClientSiteDuress(int clientSiteId);
        List<CompanyDetails> GetCompanyDetails();
        //logBookId entry for radio checklist-start
        void SaveRadioChecklistEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity);
        List<ClientSiteRadioChecksActivityStatus> GetClientSiteRadioChecksActivityDetails();
        void DeleteClientSiteRadioChecksActivity(ClientSiteRadioChecksActivityStatus ClientSiteRadioChecksActivityStatus);
        List<RadioCheckListGuardData> GetActiveGuardDetails();
        List<RadioCheckListInActiveGuardData> GetInActiveGuardDetails();
        public Guard GetGuards(int guardId);
        //logBookId entry for radio checklist-end
        public KeyVehicleLog GetCompanyDetailsVehLog(string companyName);

        //for getting logBook details of the  guard-start
        List<RadioCheckListGuardLoginData> GetActiveGuardlogBookDetails(int clientSiteId, int guardId);
        //for getting logBook details of the  guard-end

        //for getting logBook history of the  guard-start
        List<GuardLog> GetActiveGuardlogBookHistory(int clientSiteId, int guardId);
        //for getting logBook history of the  guard-end

        //for getting incident report history of the  guard-start
        List<IncidentReport> GetActiveGuardIncidentReportHistory(int clientSiteId, int guardId);
        //for getting incident report history of the  guard-end

        //for getting Key Vehicle history of the  guard-start
        List<KeyVehicleLog> GetActiveGuardKeyVehicleHistory(int clientSiteId, int guardId);
        //for getting Key Vehicle history of the  guard-end

        //for getting smartwand history of the  guard-start
        List<SmartWandScanGuardHistory> GetActiveGuardSwHistory(int clientSiteId, int guardId);
        //for getting smartwand history of the  guard-end


        //for getting list of guards not available-start
        List<RadioCheckListNotAvailableGuardData> GetNotAvailableGuardDetails();
        //for getting list of guards not available-end
        //for getting key vehicle log details of the  guard-start

        List<RadioCheckListGuardKeyVehicleData> GetActiveGuardKeyVehicleLogDetails(int clientSiteId, int guardId);
        //for getting  key vehicle log details of the  guard-end

        //for getting incident report details of the  guard-start

        List<RadioCheckListGuardIncidentReportData> GetActiveGuardIncidentReportDetails(int clientSiteId, int guardId);
        //for getting  incident report details of the  guard-end
        void SaveRadioCheckDuress(string UserID);
        public bool IsRadiocheckDuressEnabled(int UserID);
        public int UserIDDuress(int UserID);

        //rc status save Start
        void SaveClientSiteRadioCheck(ClientSiteRadioCheck clientSiteRadioCheck);
        //rc status save end

        int GetClientSiteLogBookId(int clientsiteId, LogBookType type, DateTime date);
        int GetGuardLoginId(int clientsitelogbookId, int guardId, DateTime date);
        List<GuardLog> GetGuardLogsId(int logBookId, DateTime logDate, int guardLoginId, IrEntryType type, string notes);
        void UpdateRadioChecklistEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity);
        List<GuardLogin> GetGuardLogins(int guardLoginId);

        /* new Change by dileep for p4 task 17 start*/
        void UpdateRadioChecklistLogOffEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity);
        void GetGuardManningDetails(DayOfWeek CurrentDay);
        void RemoveTheeRadioChecksActivityWithNotifcationtypeOne(int ClientSiteId);
        public void RemoveClientSiteRadioChecksGreaterthanTwoHours();
        public void SaveClientSiteRadioCheckStatusFromlogBook(ClientSiteRadioCheck clientSiteRadioCheck);
        public bool getIfAnyActivityInbufferTime(int GuardId, int ClientSiteId);
        /* new Change by dileep for p4 task 17 end*/


        //p4#48 AudioNotification - Binoy - 12-01-2024
        public void UpdateDuressAlarmPlayedStatus();


        //listing clientsites for radio check
        List<ClientSite> GetClientSites(int? Id);
        List<ClientSiteSmartWand> GetClientSiteSmartWands(int? clientSiteId);
        int GetGuardLoginId(int guardId, DateTime date);
        List<GuardLogin> GetGuardLoginsByClientSiteId(int? clientsiteId, DateTime date);

        // for global push message- start
        List<ClientType> GetUserClientTypesHavingAccess(int? userId);
        List<ClientSite> GetUserClientSitesHavingAccess(int? typeId, int? userId, string searchTerm);
        List<ClientSite> GetUserClientSitesHavingAccessRadio(int? typeId, int? userId, string searchTerm);
        List<State> GetStates();
        List<ClientSite> GetClientSitesForState(string State);
        int GetClientSiteLogBookIdGloablmessage(int clientsiteId, LogBookType type, DateTime date);
        List<ClientSite> GetAllClientSites();
        List<SelectListItem> GetUserClientSitesWithId(string types);
        // for global push message- end


        //for saving status for active guards-start
        void SaveClientSiteRadioCheckNew(ClientSiteRadioCheck clientSiteRadioCheck, GuardLog tmzdata, int controlroomGuardLoginId);
        //for saving status for active guards-end

        void EditRadioChecklistEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity);
        List<RadioCheckListGuardLoginData> GetClientSiteRadiocheckStatus(int clientSiteId, int guardId);

        void RemoveGuardLoginFromdifferentSites();

        List<KeyVehicleLog> GetKeyVehicleLogs(string truckno);


        void InsertPreviousLogBook(KeyVehicleLog keyVehicleLog);

        List<GuardLog> GetGuardLogswithKvLogData(int logBookId, DateTime logDate);

        List<GuardLog> GetGuardLogsPage(int clientSiteId, int[] linkedNormalSiteIds, int[] linkedWandSiteIds, DateTime logDate, int take, int beforeLogId, DateTime? beforeTime);

        void LogBookEntryForRcControlRoomMessages(int loginGuardId, int selectedGuardId, string subject, string notifications,
                                                    IrEntryType entryType, int type, int clientSiteId, GuardLog tmzdata);
        void LogBookEntryFromRcControlRoomMessages(int loginGuardId, int selectedGuardId, string subject, string notifications,
                                                    IrEntryType entryType, int type, int clientSiteId, GuardLog tmzdata);
        void LogBookEntryFromRcControlRoomMessagesActionList(int loginGuardId, int selectedGuardId, string subject, string notifications,
                                                         IrEntryType entryType, int type, int clientSiteId, GuardLog tmzdata, string clientSiteNameActionList);
        //do's and donts-start
        void SaveDosandDontsField(DosAndDontsField dosanddontsField);
        void DeleteDosandDontsField(int id);
        List<DosAndDontsField> GetDosandDontsFields(int type);
        void SaveActionList(ActionListNotification ActionList);
        RCActionList GetActionlist(int Cliensiteid);
        string GetUserClientSites(string searchTerm);
        int GetUserClientSitesRCList(string searchTerm);
        //do's and donts-end

        void DeleteClientSiteRadioCheckActivityStatusForKV(int id);

        /* Save push messages*/
        int SavePushMessage(RadioCheckPushMessages radioCheckPushMessages);


        void UpdateIsAcknowledged(int rcPushMessageId);

        void CopyPreviousDaysPushMessageToLogBook(List<RadioCheckPushMessages> previousDayPushmessageList, int logBookId, int guardLoginId, GuardLog tmzdata);

        List<KeyVehicleLogProfile> GetKeyVehicleLogVisitorProfile();
        List<KeyVehicleLog> GetKeyVehicleLogsByID(int Id);


        // Project 4 , Task 48, Audio notification, Added By Binoy
        void UpdateNotificationSoundPlayedStatusForGuardLogs(int logBookId, bool isControlRoomLogBook);

        List<int> GetGuardLogsNotAcknowledgedForNotificationSound();
        List<GuardLog> GetGuardLogsNotAcknowledgedForNotificationSound(int logBookId);
        bool GuardLogsUpdateNotificationSoundStatus(int guardLogId);


        void CopyPreviousDaysDuressToLogBook(List<RadioCheckPushMessages> previousDayDuressList, int logBookId, int guardLoginId, GuardLog tmzdata);


        // p6#73 timezone bug - Added by binoy 24-01-2024
        int GetClientSiteLogBookIdByLogBookMaxID(int clientsiteId, LogBookType type, out DateTime logbookDate);

        List<RadioCheckListSWReadData> GetActiveGuardSWDetails(int clientSiteId, int guardId);
        List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetailsWithPersonName(string personName);
        List<KeyVehicleLog> GetKeyVehicleLogsWithKeyNo(string KeyNo);
        List<KeyVehicleLogAuditHistory> GetAuditHistoryWithKeyVehicleLogId(int id);
        int GetClientTypeCount(int? typeId);

        List<KeyVehicleLogVisitorPersonalDetail> GetPOIListFromVisitorPersonalDetails();
        RadioCheckLogbookSiteDetails GetRadiocheckLogbookDetails();

        List<GuardLogin> GetLastLoginNew(int GuradId);

        //p1-191 hr files task 3-start
        void SaveHRSettings(HrSettings hrSettings, int[] selectSites, string[] selectedStates);
        void DeleteHRSettings(int id);
        void SaveLicensesTypes(LicenseTypes licenseTypes);
        void DeleteLicensesTypes(int id);
        //p1-191 hr files task 3-end

        //P4-79 MENU CORRECTIONS START
        List<GuardLogin> GetGuardLogs(int clientSiteId);
        //P4-79 MENU CORRECTIONS END

        List<string> GetTrailerRegosForKVL(string regoStart = null);
        List<string> GetTrailerCarsRegosForKVL(string brandStart = null);

        List<TrailerDeatilsViewModel> GetKeyVehicleLogProfileDetails(string pattern);
        public KeyVehicleLogProfile GetKeyVehicleLogVisitorProfileUsingTrailerRigo(
            string TrailerRigo1, string TrailerRigo2, string TrailerRigo3, string TrailerRigo4,
            string TrailerRigo5, string TrailerRigo6, string TrailerRigo7, string TrailerRigo8,
            int? TrailerRigo1Id, int? TrailerRigo2Id, int? TrailerRigo3Id, int? TrailerRigo4Id,
            int? TrailerRigo5Id, int? TrailerRigo6Id, int? TrailerRigo7Id, int? TrailerRigo8Id);
        public List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetailsUsingTrailerRego(string trailerRego1, string trailerRego2, string trailerRego3, string trailerRego4,
            string trailerRego5, string trailerRego6, string trailerRego7, string trailerRego8,
            int? trailerRego1Id, int? trailerRego2Id, int? trailerRego3Id, int? trailerRego4Id,
            int? trailerRego5Id, int? trailerRego6Id, int? trailerRego7Id, int? trailerRego8Id);

        public void SaveKeyVehicleLogProfileNotesByTrailerRiog(string Trailer1Rego, string Trailer2Rego, string Trailer3Rego, string Trailer4Rego, string Trailer5Rego, string Trailer6Rego, string Trailer7Rego, string Trailer8Rego,
            int? Trailer1PlateId, int? Trailer2PlateId, int? Trailer3PlateId, int? Trailer4PlateId, int? Trailer5PlateId, int? Trailer6PlateId, int? Trailer7PlateId, int? Trailer8PlateId,
            string notes);
        public int SaveKeyVehicleLogProfileWithPersonalDetailForTrailer(KeyVehicleLogVisitorPersonalDetail kvlVisitorPersonalDetail);


        public List<KeyVehicleLog> GetOpenKeyVehicleLogsByVehicleRegoForTrailer(string trailer1Rego, string trailer2Rego, string trailer3Rego, string trailer4Rego,
            string trailer5Rego, string trailer6Rego, string trailer7Rego, string trailer8Rego);


        ClientSitePoc GetEmailPOC(int id);
        ClientSitePoc GetClientSitePOCName(int id);
        int GetClientTypeByClientSiteId(int ClientSiteId);
        public void SaveClientSiteRadioCheckStatusFromlogBookNewUpdate(ClientSiteRadioCheck clientSiteRadioCheck);
        public Guard GetGuardsWtihProviderNumber(int guardId);

        public List<RCLinkedDuressClientSites> checkIfASiteisLinkedDuress(int siteId);

        public List<RCLinkedDuressClientSites> getallClientSitesLinkedDuress(int siteId);

        public List<RCLinkedDuressMaster> getallRCLinkedDuressMaster();

        bool IsRClogbookStampRequired(string StampName);

        // Optimization for polling
        bool HasNewLogs(int logBookId, int lastLogId);
        public List<ClientSiteRadioChecksActivityStatus_History> GetGuardFusionLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate, bool excludeSystemLogs);

        List<FileDownloadAuditLogs> GetFileDownloadAuditLogsData(DateTime logFromDate, DateTime logToDate);

        void CreateDownloadFileAuditLogEntry(FileDownloadAuditLogs fdal);
        bool HasRecentDownloadAuditLog(string fileName, string ipAddress, DateTime since);
        string GetStaffDocumentAuditCategory(string fileName);
        void SaveGuardLogDocumentImages(GuardLogsDocumentImages guardLogDocumentImages);


        List<GuardLogsDocumentImages> GetGuardLogDocumentImaes(int LogId);

        List<GuardLogsDocumentImages> GetGuardLogDocumentImaes(int[] logIds);

        void GetGuardManningDetailsForPublicHolidays();

        List<GuardLogsDocumentImages> GetGuardLogDocumentImaesById(int Id);
        void DeleteGuardLogDocumentImaes(int id);
        List<ClientSiteRadioChecksActivityStatus_History> GetGuardFusionLogsWithToDate(DateTime FromDate, DateTime ToDate);
        List<ClientSiteRadioCheck> GetClientSiteRadioChecksWithDate(DateTime FromDate, DateTime ToDate);

        void SaveUserLoginHistoryDetails(LoginUserHistory loginUserHistory);

        List<LoginUserHistory> GetLastLoginUsingUserHistory(int GuardId);
        void UpdateHRLockSettings(int id, bool status);
        void UpdateHRBanSettings(int id, bool status);

        List<ClientSiteRadioChecksActivityStatus> GetActiveGuardIncidentReportHistoryForRC(List<IncidentReport> IncidentReportHistory);
        List<ClientSiteRadioChecksActivityStatus_History> GetActiveGuardIncidentReportHistoryForRCNew(int clientSiteId, int guardId);

        List<IncidentReport> GetActiveGuardIncidentReportHistoryForAdmin(int guardId);


        public int GetDosandDontsFieldsCount(int type);
        public List<LanguageMaster> GetLanguages();
        public void SaveLanguages(LanguageMaster languageMaster);
        public void DeleteLanguage(int id);
        public List<LanguageDetails> GetLanguageDetails(int GuardID);

        public List<GuardHoursByQuarterViewModel> GetGuardWorkingHoursInQuater();

        List<ClientSiteRadioChecksActivityStatus_History> ClientSiteRadioChecksActivityStatus_History(int clientSiteId, DateTime date);

        public void TwoHourNoActivityNotificationForGuard();
        void SaveTestQuestionSettings(TrainingTestQuestionSettings testQuestionSettings);
        int SaveTestQuestions(TrainingTestQuestions trainingQuestions);
        void SaveTestQuestionsAnswers(int testQuestionId, List<TrainingTestQuestionsAnswers> trainingAnswers);
        void DeleteTestQuestionAnswers(int questionId);
        void DeleteTestQuestions(int testQuestionId);
        int SaveFeedbackQuestions(TrainingTestFeedbackQuestions feedbackQuestions);
        void SaveFeedbackQuestionsAnswers(int feedbackQuestionId, List<TrainingTestFeedbackQuestionsAnswers> feedbackAnswers);
        void DeleteFeedbackQuestionAnswers(int questionId);
        void DeleteFeedbanckQuestions(int feedbackQuestionId);
        public List<KPITelematicsField> GetKPITelemarics(int type);
        public void SaveKPITelematics(KPITelematicsField kpitelematics);
        public void DeleteKPITelematics(int id);


        //p5-Issue-20-Instructor-start
        List<TrainingInstructor> GetTrainingInstructorNameandPositionFields();
        public void SaveTrainingInstructorNameandPositionFields(TrainingInstructor trainingInstructor);
        public void DeleteTrainingInstructorNameandPositionFields(int id);
        //p5-Issue-20-Instructor-end

        public List<ClientSiteRadioChecksActivityStatus_History> GetGuardFusionLogs(int[] clientSiteId, DateTime logFromDate, DateTime logToDate, bool excludeSystemLogs);

        /// <summary>Of the given guard log ids, the ones a patrol car made (IsEntryByPCAR).</summary>
        HashSet<int> GetPcarGuardLogIds(IEnumerable<int> guardLogIds);

        /// <summary>GPS coordinates of the given guard logs, by guard log id (those without GPS left out).</summary>
        Dictionary<int, string> GetGuardLogGpsCoordinates(IEnumerable<int> guardLogIds);
        void DeleteTrainingCourseInstructor(int id);
        List<TrainingLocation> GetTrainingLocation();
        void SaveTrainingLocation(TrainingLocation trainingLocation);
        void DeleteTrainingLocation(int id);
        void SaveTrainingCourseCertificateRPL(TrainingCourseCertificateRPL trainingCertificateRPL);

        public List<SelectListItem> GetClassRommLocation(bool withoutSelect = true);


        void DeleteTrainingCourseCertificateRPL(int id);
        void SaveDuressApp(DuressAppField duressapp);
        public void DeleteDuressApp(int id);
        public List<DuressAppField> GetDuressAppFields(int typeId, int? siteid = 0);
        public void DeleteGuardCourseByAdmin(int Id);
        List<GuardRCLoginDetail> GetGuardRCLoginDetails();
        int SaveRCActionListMessages(RCActionListMessages rcActionListMessages);
        void SaveRCActionListMessagesClientSites(int id, int[] clientsiteids);
        void SaveRCActionListMessagesGuardLogs(RCActionListMessagesGuardLogs objGuardLogs);
        List<RCActionListMessages> GetRCActionListMessages();
        List<RCActionListMessagesClientsites> GetRCActionListMessagesClientsites();
        List<RCActionListMessagesGuardLogs> GetRCActionListMessagesGuardLogs();
        void UpdateRCActionListMessagesClientSites(int id);
        void UpdateRCActionListMessages(int id);
        List<ClientSiteLogBook> GetClientSiteLogBooks(int clientsiteId, LogBookType type, DateTime logbookDate);

        public List<FeedbackTemplateViewModel> GetFeedbackTemplates();
        List<string> GetDocketSerialNumbers(string regoStart = null);

        public MobileLogActivityProfile SaveLogActivityProfile(string profileName, out string msg);
        public List<MobileLogActivityProfile> GetMobileLogActivityProfiles();
        public MobileLogActivityProfile UpdateLogActivityProfile(MobileLogActivityProfile _profile, out string msg);
        public bool DeleteLogActivityProfile(int profileId, out string msg);
        bool HasMessageBeenSentToday(int messageId, DateTime date);
        void MarkMessageSentToday(int messageId, DateTime date);

        //public int SaveGuardLogandReturnId(GuardLog guardLog);
        void DeleteRCActionListMessagesClientSites(int id);
        void DeleteRCActionListMessages(int id);

        List<ClientSiteSmartWandTagsHitLog> GetGuardLogsWithWandStrikes(PatrolRequest patrolRequest, bool excludeSystemLogs);

        public List<SiteTagStatus> GetSiteTagStatus(int clientId);

        public List<SiteTagStatusPending> GetTagStatusPending(int clientId);
        void SaveDocketHistory(KeyVehicleLogDocketHistory _KeyVehicleLogDocketHistory);
        List<KeyVehicleLogDocketHistory> GetKeyVehicleLogsWithDockets(int[] clientSiteIds, DateTime logFromDate, DateTime logToDate);
        List<KeyVehicleLogDocketHistory> GetKeyVehicleLogsDocketsHistory(int keyvehiclelogid);
        int GetLatestQuestionNumber(int hrsettingsId, int tqnumberId);
        Task<List<GuardLogDto>> GetSiteLogAsync(int clientsiteId, int lastLogId = 0);
        Task<List<GuardLogDto>> GetSiteLogPageAsync(int clientsiteId, int beforeLogId, int pageSize, IReadOnlyCollection<int> logIds = null);
        public void DeleteGuardLogDocumentImagesByLogId(int guardLogId, string fileName);

        public List<SiteTagStatusPendingNew> GetTagStatusPendingForSpecificGuard(int clientId, int guardId);

        Task SavePcarSaveVisitTimeAsync(PcarRouteDailyVisits dailyVisit);
        public List<MobileCrowdControlReportData> GetMobileCrowdControlLogs(int clientSiteId, int logBookId, DateTime logFromDate, DateTime logToDate);
        List<GuardLog> GetGuardLogswithClientSiteIds(int[] clientSiteIds, DateTime logDate);

        public bool SaveOfflineFileRecordError(OfflineFilesRecordsNotSynced _offlineFilesRecordsNotSynced);
        public bool SaveOfflinePostActivityLogDataError(PostActivityRequestLocalCacheOfflineNotSynced _offlineRecordNotSynced);

        public bool SaveOfflinePatrolCarLogDataError(PatrolCarLogRequestLocalCacheOfflineNotSynced _offlineRecordNotSynced);
        public bool SaveSyncOfflineCustomFieldLogDataError(CustomFieldLogRequestHeadLocalCacheOfflineNotSynced _offlineRecordNotSynced);
        public bool SaveSyncIrOfflineFilesAttachmentsCacheNotSyncedDataError(irOfflineFilesAttachmentsCacheNotSynced _offlineRecordNotSynced);
        public bool SaveSyncIrOfflineCacheNotSyncedDataError(irOfflineCacheNotSynced _offlineRecordNotSynced);
        public void SaveKeyVehicleLogPax(KeyVehicleLogPax keyVehicleLogPax);
        List<KeyVehicleLogPax> GetKeyVehicleLogPaxs();

        public void DeleteKeyVehicleLogPax(int id);
        List<SiteTagStatusPendingNew> GetTagStatusPendingForSpecificClientSite(int clientId, DateTime fromDate, DateTime ToDate);
        object GetClientSiteFrequencyData(int clientSiteId);
        bool HasRequiredWandTags(int clientSiteId);
        bool IsRcControlRoomSite(int clientSiteId);
        int GetCompletedPatrolRounds(int clientSiteId);
        bool IsClientSitePatrolFrequencyPerDay(int clientSiteId);
        int GetClientSitePatrolTargetPerDay(int clientSiteId);
        void AddFqMilestoneFusionActivity(int clientSiteId, GuardLog fqGuardLog);
        public void DeleteOnBoardUsersCourseByAdmin(int Id);
        string GetTagScanGpsFromLogBook(int RecordId);
        List<ActivityModelDTO> GetActivityModels();
    }

    public class GuardLogDataProvider : IGuardLogDataProvider
    {
        private readonly CityWatchDbContext _context;
        private readonly ILogbookDataService _logbookDataService;
        private readonly IClientSiteWandDataProvider _clientSiteWandDataProvider;

        /* Tracking feature pack: optional publisher, no-op unless a subscriber activated
           the bus. See CityWatch.Events.NullDomainEventPublisher. */
        private readonly CityWatch.Events.IDomainEventPublisher _events;

        public GuardLogDataProvider(CityWatchDbContext context,
            ILogbookDataService logbookDataService,
            IClientSiteWandDataProvider clientSiteWandDataProvider,
            CityWatch.Events.IDomainEventPublisher events = null)
        {
            _context = context;
            _logbookDataService = logbookDataService;
            _clientSiteWandDataProvider = clientSiteWandDataProvider;
            _events = events ?? CityWatch.Events.NullDomainEventPublisher.Instance;
        }

        public List<GuardLog> GetGuardLogs(int logBookId, DateTime logDate)
        {
            return _context.GuardLogs
                .Where(z => z.ClientSiteLogBookId == logBookId && z.EventDateTime >= logDate && z.EventDateTime < logDate.AddDays(1))
                .Include(z => z.ClientSiteLogBook)
                .Include(z => z.GuardLogin.Guard)
                .OrderBy(z => z.Id)
                .ThenBy(z => z.EventDateTime)
                .ToList();



        }

        /* Every entry of one logbook: the logbook is the site's business day (ClientSiteLogBook.Date),
           which is how the AuditSiteLog Guard Logs tab selects entries. GetGuardLogs(logBookId, logDate)
           above also filters on EventDateTime, which is server (Sydney) time, so for a site behind the
           server it drops the end of the day - for Perth everything after about 21:00 local, including
           IRs raised then. That method is left as it is because the mobile app, KPI import and IR API
           rely on it; the guard log PDF uses this one. Same includes and order. */
        public List<GuardLog> GetGuardLogsOfLogBook(int logBookId)
        {
            return _context.GuardLogs
                .Where(z => z.ClientSiteLogBookId == logBookId)
                .Include(z => z.ClientSiteLogBook)
                .Include(z => z.GuardLogin.Guard)
                .OrderBy(z => z.Id)
                .ThenBy(z => z.EventDateTime)
                .ToList();
        }



        public List<ClientSiteRadioChecksActivityStatus_History> ClientSiteRadioChecksActivityStatus_History(int clientSiteId, DateTime date)
        {
            // Fetch the records
            var result = _context.ClientSiteRadioChecksActivityStatus_History
                .Where(z => z.ClientSiteId == clientSiteId && z.EventDateTime >= date && z.EventDateTime < date.AddDays(1))
                .ToList();

            // Update EventDateTime based on the available Last*CreatedTime
            foreach (var item in result)
            {
                item.EventDateTime = item.LastIRCreatedTime ?? item.LastKVCreatedTime ?? item.LastLBCreatedTime ?? item.LastSWCreatedTime ?? item.EventDateTime;
            }

            return result;
        }


        public List<GuardLog> GetGuardLogswithKvLogData(int logBookId, DateTime logDate)
        {
            var result = new List<GuardLog>();
            if (logBookId != 0)
            {
                var clientSiteId = _context.ClientSiteLogBooks.Where(x => x.Id == logBookId).FirstOrDefault().ClientSiteId;
                if (clientSiteId != null)
                {
                    //var clientSiteLogBook = _context.ClientSiteLogBooks.Where(x => x.ClientSiteId == clientSiteId && x.Date == DateTime.Now.Date).Select(x => x.Id).ToList();
                    var clientSiteLogBook = _context.ClientSiteLogBooks.Where(x => x.ClientSiteId == clientSiteId && x.Date == logDate.Date).Select(x => x.Id).ToList();
                    if (clientSiteLogBook.Count != 0)
                    {
                        //result = _context.GuardLogs
                        //   .Where(z => clientSiteLogBook.Contains(z.ClientSiteLogBookId) && (z.EventDateTime >= logDate && z.EventDateTime < logDate.AddDays(1)))
                        //   .Include(z => z.ClientSiteLogBook)
                        //   .Include(z => z.GuardLogin.Guard)
                        //   .OrderBy(z => z.Id)
                        //   .ThenBy(z => z.EventDateTime)
                        //   .ToList();

                        // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- modified by Binoy - 02-02-2024
                        result = _context.GuardLogs
                          .Where(z => clientSiteLogBook.Contains(z.ClientSiteLogBookId))
                          .Include(z => z.ClientSiteLogBook)
                          .Include(z => z.GuardLogin.Guard)
                          .OrderBy(z => z.Id)
                          .ThenBy(z => z.EventDateTime)
                          .ToList();

                    }
                }
                else
                {
                    return result;
                }

            }
            else
            {
                //result = _context.GuardLogs
                //  .Where(z => z.ClientSiteLogBookId == logBookId && (z.EventDateTime >= logDate && z.EventDateTime < logDate.AddDays(1)))
                //  .Include(z => z.ClientSiteLogBook)
                //  .Include(z => z.GuardLogin.Guard)
                //  .OrderBy(z => z.Id)
                //  .ThenBy(z => z.EventDateTime)
                //  .ToList();
            }

            return result;
        }

        /// <summary>
        /// One page of the daily log: the site's own entries for the day (all logbook types, as
        /// GetGuardLogswithKvLogData), plus linked sites' normal entries (linkedNormalSiteIds) and
        /// wand entries (linkedWandSiteIds), in display order EventDateTimeLocal DESC, Id DESC.
        /// take 0 returns the whole day. beforeLogId/beforeTime are the last entry the caller already
        /// shows (its Id and EventDateTimeLocal); the page then starts after it. The cursor is by value,
        /// so it still works if that entry has since been deleted.
        /// </summary>
        public List<GuardLog> GetGuardLogsPage(int clientSiteId, int[] linkedNormalSiteIds, int[] linkedWandSiteIds, DateTime logDate, int take, int beforeLogId, DateTime? beforeTime)
        {
            linkedNormalSiteIds ??= Array.Empty<int>();
            linkedWandSiteIds ??= Array.Empty<int>();

            var siteIds = linkedNormalSiteIds.Concat(linkedWandSiteIds).Append(clientSiteId).Distinct().ToArray();
            var logBooks = _context.ClientSiteLogBooks
                .Where(x => siteIds.Contains(x.ClientSiteId) && x.Date == logDate.Date)
                .Select(x => new { x.Id, x.ClientSiteId })
                .ToList();

            var ownLogBookIds = logBooks.Where(x => x.ClientSiteId == clientSiteId).Select(x => x.Id).ToArray();
            var normalLogBookIds = logBooks.Where(x => x.ClientSiteId != clientSiteId && linkedNormalSiteIds.Contains(x.ClientSiteId)).Select(x => x.Id).ToArray();
            var wandLogBookIds = logBooks.Where(x => x.ClientSiteId != clientSiteId && linkedWandSiteIds.Contains(x.ClientSiteId)).Select(x => x.Id).ToArray();
            if (ownLogBookIds.Length == 0 && normalLogBookIds.Length == 0 && wandLogBookIds.Length == 0)
                return new List<GuardLog>();

            var query = _context.GuardLogs
                .Where(z => ownLogBookIds.Contains(z.ClientSiteLogBookId)
                    || (normalLogBookIds.Contains(z.ClientSiteLogBookId) && z.WAND_TAG_ENTRY_TYPE == ScanningType.Normal)
                    || (wandLogBookIds.Contains(z.ClientSiteLogBookId) && z.WAND_TAG_ENTRY_TYPE != ScanningType.Normal));

            if (beforeLogId > 0)
            {
                // Entries without a local time sort last (as NULLs do in DESC order)
                if (beforeTime.HasValue)
                {
                    // The column is SQL datetime (1/300 s steps) but comes back rounded to the millisecond,
                    // e.g. 17.4666667 reads as 17.467, so "same time as the cursor" is a 1 ms window either
                    // side; neighbouring datetime values are at least 3 ms apart.
                    var cursorFrom = beforeTime.Value.AddMilliseconds(-1);
                    var cursorTo = beforeTime.Value.AddMilliseconds(1);
                    query = query.Where(z => z.EventDateTimeLocal < cursorFrom
                        || (z.EventDateTimeLocal >= cursorFrom && z.EventDateTimeLocal <= cursorTo && z.Id < beforeLogId)
                        || z.EventDateTimeLocal == null);
                }
                else
                {
                    query = query.Where(z => z.EventDateTimeLocal == null && z.Id < beforeLogId);
                }
            }

            query = query.OrderByDescending(z => z.EventDateTimeLocal).ThenByDescending(z => z.Id);
            if (take > 0)
                query = query.Take(take);

            return query
                .Include(z => z.ClientSiteLogBook)
                .Include(z => z.GuardLogin.Guard)
                .ToList();
        }


        // Project 4 , Task 48, Audio notification, By Binoy -- Start
        public void UpdateNotificationSoundPlayedStatusForGuardLogs(int logBookId, bool isControlRoomLogBook)
        {
            if (isControlRoomLogBook)
            {
                var ControlRoomLog = _context.RadioCheckPushMessages.Where(x => x.Id == logBookId).SingleOrDefault();
                if (ControlRoomLog != null)
                {
                    ControlRoomLog.PlayNotificationSound = false;
                    _context.SaveChanges();
                }
                return;
            }
            else
            {
                var GuardLogRecord = _context.GuardLogs.Where(x => x.Id == logBookId).SingleOrDefault();
                if (GuardLogRecord != null)
                {
                    GuardLogRecord.PlayNotificationSound = false;
                    _context.SaveChanges();

                }
                return;
            }
        }

        public List<int> GetGuardLogsNotAcknowledgedForNotificationSound()
        {
            //List<int?> returnId = null;
            var TonotifySoundList = _context.RadioCheckPushMessages.Where(x => x.IsAcknowledged == 1 && x.PlayNotificationSound == true).Select(x => x.Id).ToList();
            //var returnId = TonotifySoundList.Select(x => x.Id).ToList();
            var returnId = TonotifySoundList;
            //foreach (var t in TonotifySoundList)
            //{
            //    returnId.Add(t.Id);
            //}            
            return returnId;
        }

        public List<GuardLog> GetGuardLogsNotAcknowledgedForNotificationSound(int logBookId)
        {
            // Guard replies only. IR logbook entries are also IrEntryType.Normal, so without the
            // IsIRReportTypeEntry check every IR popped up as a "New Message from Guard" for the other guards on site.
            return _context.GuardLogs
                .Where(x => x.ClientSiteLogBookId == logBookId && x.PlayNotificationSound == true && x.IrEntryType == IrEntryType.Normal && !x.IsIRReportTypeEntry && x.GuardLoginId != null)
                .Include(x => x.GuardLogin.Guard)
                .ToList();
        }

        public bool GuardLogsUpdateNotificationSoundStatus(int guardLogId)
        {
            var log = _context.GuardLogs.FirstOrDefault(x => x.Id == guardLogId);
            if (log != null)
            {
                log.PlayNotificationSound = false;
                _context.SaveChanges();
                return true;
            }
            return false;
        }

        // Project 4 , Task 48, Audio notification, By Binoy -- End

        public bool HasNewLogs(int logBookId, int lastLogId)
        {
            return _context.GuardLogs.Any(x => x.ClientSiteLogBookId == logBookId && x.Id > lastLogId);
        }


        public List<GuardLog> GetGuardLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate, bool excludeSystemLogs)
        {



            //return _context.GuardLogs
            //    .Where(z => z.ClientSiteLogBook.ClientSiteId == clientSiteId && z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog
            //            && z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate &&
            //            (!excludeSystemLogs || (excludeSystemLogs && (!z.IsSystemEntry || z.IrEntryType.HasValue))))
            //    .Include(z => z.GuardLogin.Guard)
            //    .OrderBy(z => z.EventDateTimeLocal.HasValue? z.EventDateTimeLocal : z.EventDateTime) // p6#73 timezone bug - Modified by binoy 29-01-2024
            //    .ThenBy(z => z.Id)
            //    //.OrderBy(z => z.Id)
            //    //.ThenBy(z => z.EventDateTime)
            //    .ToList();
            //removed && z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog
            //var data = _context.GuardLogs
            //   .Where(z => z.ClientSiteLogBook.ClientSiteId == clientSiteId 
            //           && z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate &&
            //           (!excludeSystemLogs || (excludeSystemLogs && (!z.IsSystemEntry || z.IrEntryType.HasValue))))
            //   .Include(z => z.GuardLogin.Guard)
            //   .ToList();
            var data = _context.GuardLogs
               .Where(z => z.ClientSiteLogBook.ClientSiteId == clientSiteId && z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog
                       && z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate &&
                       (!excludeSystemLogs || (excludeSystemLogs && (!z.IsSystemEntry || z.IrEntryType.HasValue))))
               .Include(z => z.GuardLogin.Guard);

            var returnData = data.OrderBy(z => z.EventDateTimeLocal.HasValue ? z.EventDateTimeLocal : z.EventDateTime)
                .ThenBy(z => z.Id)
                .ToList();

            return returnData;
        }

        public GuardLog GetLatestGuardLog(int clientSiteId, int guardId)
        {
            var latestGuardLogin = _context.GuardLogins
                                    .Where(z => z.ClientSiteId == clientSiteId && z.GuardId == guardId)
                                    .OrderByDescending(x => x.Id)
                                    .FirstOrDefault();

            if (latestGuardLogin != null)
            {
                return _context.GuardLogs.Where(z => z.GuardLoginId == latestGuardLogin.Id)
                                            .OrderBy(z => z.Id)
                                            .ThenBy(z => z.EventDateTime)
                                            .LastOrDefault();
            }

            return null;
        }

        public ClientSiteDuress GetClientSiteDuress(int clientSiteId)
        {
            return _context.ClientSiteDuress
                .Where(z => z.ClientSiteId == clientSiteId)
                .OrderBy(z => z.Id)
                .LastOrDefault();
        }

        public void SaveClientSiteDuress(int clientSiteId, int guardId, string gpsCoordinates, string enabledAddress, GuardLog tmzdata, int linkedDuressParentSiteId, int isLinkedDuressParentSite)
        {
            var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)tmzdata.EventDateTimeUtcOffsetMinute);  // p6#73 timezone bug - Added by binoy 24-01-2024
            _context.ClientSiteDuress.Add(new ClientSiteDuress()
            {
                ClientSiteId = clientSiteId,
                IsEnabled = true,
                EnabledBy = guardId,
                EnabledDate = localDateTime, //DateTime.Today,
                GpsCoordinates = gpsCoordinates,
                EnabledAddress = enabledAddress,
                PlayDuressAlarm = true,
                EnabledDateTimeLocal = tmzdata.EventDateTimeLocal,
                EnabledDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                EnabledDateTimeZone = tmzdata.EventDateTimeZone,
                EnabledDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                EnabledDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                IsLinkedDuressParentSite = isLinkedDuressParentSite,
                LinkedDuressParentSiteId = linkedDuressParentSiteId


            });
            _context.SaveChanges();

            /* Tracking observes duress; it never gates it. The alert path above is already
               committed and complete before this line runs (D17). */
            _events.Publish(new CityWatch.Events.Events.DuressActivated(guardId, null, clientSiteId, gpsCoordinates, DateTime.UtcNow));
        }
        //To Save ActionList
        public void SaveActionList(ActionListNotification ActionList)
        {
            var ActionListToUpdate = _context.ActionListNotification.SingleOrDefault(x => x.ClientSiteID == ActionList.ClientSiteID);
            if (ActionListToUpdate == null)
            {
                _context.ActionListNotification.Add(new ActionListNotification()
                {
                    ClientSiteID = ActionList.ClientSiteID,
                    AlarmKeypadCode = ActionList.AlarmKeypadCode,
                    Physicalkey = ActionList.Physicalkey,
                    CombinationLook = ActionList.CombinationLook,
                    Action1 = ActionList.Action1,
                    Action2 = ActionList.Action2,
                    Action3 = ActionList.Action3,
                    Action4 = ActionList.Action4,
                    Action5 = ActionList.Action5,
                    CommentsForControlRoomOperator = ActionList.CommentsForControlRoomOperator,
                    Message = ActionList.Message
                });
            }
            else
            {
                ActionListToUpdate.AlarmKeypadCode = ActionList.AlarmKeypadCode;
                ActionListToUpdate.Physicalkey = ActionList.Physicalkey;
                ActionListToUpdate.CombinationLook = ActionList.CombinationLook;
                ActionListToUpdate.Action1 = ActionList.Action1;
                ActionListToUpdate.Action2 = ActionList.Action2;
                ActionListToUpdate.Action3 = ActionList.Action3;
                ActionListToUpdate.Action4 = ActionList.Action4;
                ActionListToUpdate.Action5 = ActionList.Action5;
                ActionListToUpdate.CommentsForControlRoomOperator = ActionList.CommentsForControlRoomOperator;
                ActionListToUpdate.Message = ActionList.Message;
            }

            _context.SaveChanges();


        }

        public void SaveGuardLog(GuardLog guardLog)
        {
            //if (guardLog.Id == 0)
            //{
            //    _context.GuardLogs.Add(new GuardLog()
            //    {
            //        ClientSiteLogBookId = guardLog.ClientSiteLogBookId,
            //        EventDateTime = guardLog.EventDateTime,
            //        Notes = guardLog.Notes,
            //        GuardLoginId = guardLog.GuardLoginId,
            //        IsSystemEntry = guardLog.IsSystemEntry,
            //        IrEntryType = guardLog.IrEntryType,
            //        RcPushMessageId = guardLog.RcPushMessageId,
            //        EventDateTimeLocal = guardLog.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
            //        EventDateTimeLocalWithOffset = guardLog.EventDateTimeLocalWithOffset,
            //        EventDateTimeZone = guardLog.EventDateTimeZone,
            //        EventDateTimeZoneShort = guardLog.EventDateTimeZoneShort,
            //        EventDateTimeUtcOffsetMinute = guardLog.EventDateTimeUtcOffsetMinute, // Task p6#73_TimeZone issue -- added by Binoy - End

            //        PlayNotificationSound = guardLog.PlayNotificationSound,
            //        GpsCoordinates = guardLog.GpsCoordinates,
            //        IsIRReportTypeEntry = guardLog.IsIRReportTypeEntry,
            //        RcLogbookStamp = guardLog.RcLogbookStamp,
            //        EventType = guardLog.EventType,
            //        WAND_TAG_ENTRY_TYPE = guardLog.WAND_TAG_ENTRY_TYPE,
            //        IsOfflineRecord = guardLog.IsOfflineRecord,
            //        OfflineRecordSyncDateTime = guardLog.OfflineRecordSyncDateTime,
            //        TagScanHitLogRefId = guardLog.TagScanHitLogRefId,
            //        EventMobileUtcDateTime = guardLog.EventMobileUtcDateTime,
            //        CallSignId = guardLog.CallSignId,
            //        PositionId = guardLog.PositionId,
            //        IsEntryByPCAR = guardLog.IsEntryByPCAR,
            //        EntryPassedByPCARclientsiteId = guardLog.EntryPassedByPCARclientsiteId
            //    });
            //}
            //else
            //{
            //    var guardLogToUpdate = _context.GuardLogs.SingleOrDefault(x => x.Id == guardLog.Id);
            //    if (guardLogToUpdate == null)
            //        throw new InvalidOperationException();

            //    guardLogToUpdate.Notes = guardLog.Notes;

            //    var linkedGuardLogs = _context.GuardLogsLinked.Where(x => x.GuardLogId == guardLog.Id).ToList();
            //    if (linkedGuardLogs.Any())
            //    {
            //        foreach (var r in linkedGuardLogs)
            //        {
            //            var linkedguardLogToUpdate = _context.GuardLogs.SingleOrDefault(x => x.Id == r.LinkedGuardLogId);
            //            if (linkedguardLogToUpdate != null)
            //            {
            //                linkedguardLogToUpdate.Notes = guardLog.Notes;
            //            }

            //        }
            //    }
            //}
            //_context.SaveChanges();

            // ####### Moved the logic to below function to return id in mobile app call (Binoy 17-06-2026) #####
            var id = SaveGuardLogAndReturnId(guardLog);
        }

        public int SaveGuardLogAndReturnId(GuardLog guardLog)
        {
            int id;

            if (guardLog.Id == 0)
            {
                var newGuardLog = new GuardLog()
                {
                    ClientSiteLogBookId = guardLog.ClientSiteLogBookId,
                    EventDateTime = guardLog.EventDateTime,
                    Notes = guardLog.Notes,
                    GuardLoginId = guardLog.GuardLoginId,
                    IsSystemEntry = guardLog.IsSystemEntry,
                    IrEntryType = guardLog.IrEntryType,
                    RcPushMessageId = guardLog.RcPushMessageId,
                    EventDateTimeLocal = guardLog.EventDateTimeLocal,
                    EventDateTimeLocalWithOffset = guardLog.EventDateTimeLocalWithOffset,
                    EventDateTimeZone = guardLog.EventDateTimeZone,
                    EventDateTimeZoneShort = guardLog.EventDateTimeZoneShort,
                    EventDateTimeUtcOffsetMinute = guardLog.EventDateTimeUtcOffsetMinute,
                    PlayNotificationSound = guardLog.PlayNotificationSound,
                    GpsCoordinates = guardLog.GpsCoordinates,
                    IsIRReportTypeEntry = guardLog.IsIRReportTypeEntry,
                    RcLogbookStamp = guardLog.RcLogbookStamp,
                    EventType = guardLog.EventType,
                    WAND_TAG_ENTRY_TYPE = guardLog.WAND_TAG_ENTRY_TYPE,
                    IsOfflineRecord = guardLog.IsOfflineRecord,
                    OfflineRecordSyncDateTime = guardLog.OfflineRecordSyncDateTime,
                    TagScanHitLogRefId = guardLog.TagScanHitLogRefId,
                    EventMobileUtcDateTime = guardLog.EventMobileUtcDateTime,
                    CallSignId = guardLog.CallSignId,
                    PositionId = guardLog.PositionId,
                    IsEntryByPCAR = guardLog.IsEntryByPCAR,
                    EntryPassedByPCARclientsiteId = guardLog.EntryPassedByPCARclientsiteId
                };

                _context.GuardLogs.Add(newGuardLog);
                _context.SaveChanges();

                id = newGuardLog.Id; // EF populates identity after SaveChanges
            }
            else
            {
                var guardLogToUpdate = _context.GuardLogs.SingleOrDefault(x => x.Id == guardLog.Id);
                if (guardLogToUpdate == null)
                    throw new InvalidOperationException();

                guardLogToUpdate.Notes = guardLog.Notes;

                // Updating if note is updated from normal site
                var linkedGuardLogs = _context.GuardLogsLinked.Where(x => x.GuardLogId == guardLog.Id).ToList();
                foreach (var r in linkedGuardLogs)
                {
                    var linkedguardLogToUpdate = _context.GuardLogs.SingleOrDefault(x => x.Id == r.LinkedGuardLogId);

                    if (linkedguardLogToUpdate != null)
                    {
                        linkedguardLogToUpdate.Notes = guardLog.Notes;
                    }
                }

                // Updating if note is updated from PCAR site
                var reverseLinkedGuardLogs = _context.GuardLogsLinked.Where(x => x.LinkedGuardLogId == guardLog.Id).ToList();
                foreach (var r in reverseLinkedGuardLogs)
                {
                    var reverselinkedguardLogToUpdate = _context.GuardLogs.SingleOrDefault(x => x.Id == r.GuardLogId);

                    if (reverselinkedguardLogToUpdate != null)
                    {
                        reverselinkedguardLogToUpdate.Notes = guardLog.Notes;
                    }
                }

                _context.SaveChanges();

                id = guardLog.Id;
            }

            return id;
        }

        public void DeleteGuardLog(int id)
        {
            var guardLogToDelete = _context.GuardLogs.SingleOrDefault(x => x.Id == id);
            if (guardLogToDelete == null)
                throw new InvalidOperationException();

            _context.Remove(guardLogToDelete);

            var linkedGuardLogs = _context.GuardLogsLinked.Where(x => x.GuardLogId == id).ToList();
            if (linkedGuardLogs.Any())
            {
                foreach (var r in linkedGuardLogs)
                {
                    var linkedguardLogToRemove = _context.GuardLogs.SingleOrDefault(x => x.Id == r.LinkedGuardLogId);
                    if (linkedguardLogToRemove != null)
                    {
                        _context.Remove(linkedguardLogToRemove);
                    }
                }

                _context.RemoveRange(linkedGuardLogs);
            }

            // Deleting if note is deleted from PCAR site
            var reverselinkedGuardLogs = _context.GuardLogsLinked.Where(x => x.LinkedGuardLogId == id).ToList();
            if (reverselinkedGuardLogs.Any())
            {
                foreach (var r in reverselinkedGuardLogs)
                {
                    var reverselinkedguardLogToRemove = _context.GuardLogs.SingleOrDefault(x => x.Id == r.GuardLogId);
                    if (reverselinkedguardLogToRemove != null)
                    {
                        _context.Remove(reverselinkedguardLogToRemove);
                    }
                }
                _context.RemoveRange(reverselinkedGuardLogs);
            }

            _context.SaveChanges();
        }

        public int LinkGuardLogIds(int GuardLogId, int LinkGuardLogId)
        {
            GuardLogsLinked _guardLogsLinked = new GuardLogsLinked()
            {
                GuardLogId = GuardLogId,
                LinkedGuardLogId = LinkGuardLogId
            };

            _context.GuardLogsLinked.Add(_guardLogsLinked);
            _context.SaveChanges();

            return _guardLogsLinked.Id;
        }

        public List<GuardLogsLinked> GetLinkGuardLogIds(int LogId)
        {
            return _context.GuardLogsLinked.Where(x => x.GuardLogId == LogId || x.LinkedGuardLogId == LogId).ToList();
        }

        public List<KeyVehicleLog> GetOpenKeyVehicleLogsByVehicleRego(string vehicleRego)
        {
            var results = _context.KeyVehicleLogs.Where(x => x.VehicleRego == vehicleRego && !x.ExitTime.HasValue && !x.HasLoadVariation && x.EntryTime >= DateTime.Today);

            results.Include(x => x.ClientSiteLogBook)
                .ThenInclude(x => x.ClientSite)
                .Load();


            return results.ToList();
        }

        public List<KeyVehicleLog> GetOpenKeyVehicleLogsByVehicleRegoForTrailer(string trailer1Rego, string trailer2Rego, string trailer3Rego, string trailer4Rego,
            string trailer5Rego, string trailer6Rego, string trailer7Rego, string trailer8Rego)
        {
            var results = _context.KeyVehicleLogs.Where(x =>
            (((x.Trailer1Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer2Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer3Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer4Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer5Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer6Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer7Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) || (x.Trailer8Rego == trailer1Rego && !string.IsNullOrEmpty(trailer1Rego)) ||
                    (x.Trailer1Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer2Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer3Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer4Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer5Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer6Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer7Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) || (x.Trailer8Rego == trailer2Rego && !string.IsNullOrEmpty(trailer2Rego)) ||
                    (x.Trailer1Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer2Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer3Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer4Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer5Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer6Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer7Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) || (x.Trailer8Rego == trailer3Rego && !string.IsNullOrEmpty(trailer3Rego)) ||
                    (x.Trailer1Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer2Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer3Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer4Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer5Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer6Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer7Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) || (x.Trailer8Rego == trailer4Rego && !string.IsNullOrEmpty(trailer4Rego)) ||
                    (x.Trailer1Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer2Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer3Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer4Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer5Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer6Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer7Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) || (x.Trailer8Rego == trailer5Rego && !string.IsNullOrEmpty(trailer5Rego)) ||
                    (x.Trailer1Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer2Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer3Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer4Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer5Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer6Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer7Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) || (x.Trailer8Rego == trailer6Rego && !string.IsNullOrEmpty(trailer6Rego)) ||
                    (x.Trailer1Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer2Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer3Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer4Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer5Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer6Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer7Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) || (x.Trailer8Rego == trailer7Rego && !string.IsNullOrEmpty(trailer7Rego)) ||
                    (x.Trailer1Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer2Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer3Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer4Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer5Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer6Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer7Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego)) || (x.Trailer8Rego == trailer8Rego && !string.IsNullOrEmpty(trailer8Rego))))
            && !x.ExitTime.HasValue && !x.HasLoadVariation && x.EntryTime >= DateTime.Today);

            results.Include(x => x.ClientSiteLogBook)
                .ThenInclude(x => x.ClientSite)
                .Load();

            return results.ToList();
        }



        public List<KeyVehicleLog> GetKeyVehicleLogs(int logBookId)
        {
            var results = _context.KeyVehicleLogs.Where(z => z.ClientSiteLogBookId == logBookId);

            results.Include(x => x.ClientSiteLogBook)
                .Include(x => x.GuardLogin)
                .Include(x => x.ClientSiteLocation)
                .Include(x => x.ClientSitePoc)
                .Load();

            return results.OrderBy(z => z.EntryTime).ToList();
        }

        public List<KeyVehicleLog> GetKeyVehicleLogs(int[] clientSiteIds, DateTime logFromDate, DateTime logToDate)
        {
            // Read-only reporting query. The old version executed the same query twice
            // (once through .Load() for the log book include, once through ToList) with
            // full change tracking, which made long date ranges very slow.
            return _context.KeyVehicleLogs
               .AsNoTrackingWithIdentityResolution()
               .Where(z => clientSiteIds.Contains(z.ClientSiteLogBook.ClientSiteId) && z.ClientSiteLogBook.Type == LogBookType.VehicleAndKeyLog
                            && z.EntryTime >= logFromDate && z.EntryTime < logToDate.AddDays(1))
               .Include(z => z.GuardLogin.Guard)
               .Include(x => x.ClientSiteLocation)
               .Include(x => x.ClientSitePoc)
               .Include(x => x.ClientSiteLogBook)
               .ThenInclude(z => z.ClientSite)
               .OrderBy(z => z.EntryTime)
               .ToList();
        }
        // Lean aggregate for the KPI report charts: per-day entry counts only, grouped in
        // SQL — no entities, no includes. Day bucket is the logbook's business day
        // (ClientSiteLogBook.Date). Split into two simple queries instead of a join+group:
        // the logbook lookup is tiny, and the log count then groups on the indexed FK
        // column alone, so SQL never has to join or scan VehicleKeyLogs by date.
        public List<KeyValuePair<DateTime, int>> GetKeyVehicleLogDailyEntryCounts(int clientSiteId, DateTime logFromDate, DateTime logToDate)
        {
            // 1. Logbooks of the site for the range: a few hundred rows of (Id, Date)
            var logBookDates = _context.ClientSiteLogBooks
                .AsNoTracking()
                .Where(x => x.ClientSiteId == clientSiteId
                            && x.Type == LogBookType.VehicleAndKeyLog
                            && x.Date >= logFromDate && x.Date < logToDate.AddDays(1))
                .Select(x => new { x.Id, x.Date })
                .ToList();

            if (logBookDates.Count == 0)
                return new List<KeyValuePair<DateTime, int>>();

            // 2. Entry counts per logbook id (single-table GROUP BY on the FK column)
            var logBookIds = logBookDates.Select(x => x.Id).ToList();
            var countsByLogBook = _context.KeyVehicleLogs
                .AsNoTracking()
                .Where(z => logBookIds.Contains(z.ClientSiteLogBookId))
                .GroupBy(z => z.ClientSiteLogBookId)
                .Select(g => new { LogBookId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.LogBookId, x => x.Count);

            // 3. Stitch in memory: logbook date -> summed count
            return logBookDates
                .GroupBy(x => x.Date.Date)
                .Select(g => new KeyValuePair<DateTime, int>(
                    g.Key,
                    g.Sum(x => countsByLogBook.TryGetValue(x.Id, out var count) ? count : 0)))
                .Where(x => x.Value > 0)
                .ToList();
        }

        public List<KeyVehicleLog> GetKeyVehicleLogsWithPOI(int[] clientSiteIds, int[] personOfInterestIds, DateTime logFromDate, DateTime logToDate)

        {
            var results = _context.KeyVehicleLogs
               .Where(z => clientSiteIds.Contains(z.ClientSiteLogBook.ClientSiteId) && z.ClientSiteLogBook.Type == LogBookType.VehicleAndKeyLog
                            && z.EntryTime >= logFromDate && z.EntryTime < logToDate.AddDays(1))
               .Include(z => z.GuardLogin.Guard)
               .Include(x => x.ClientSiteLocation)
               .Include(x => x.ClientSitePoc);

            results.Include(x => x.ClientSiteLogBook)
               .ThenInclude(z => z.ClientSite)
               .Load();

            return results.OrderBy(z => z.EntryTime).ToList();
        }
        public KeyVehicleLog GetKeyVehicleLogById(int id)
        {
            return _context.KeyVehicleLogs
                .Include(z => z.GuardLogin.Guard)
                .Include(z => z.ClientSiteLogBook)
                .ThenInclude(z => z.ClientSite)
                .Include(z => z.ClientSitePoc)
                .Include(z => z.ClientSiteLocation)
                .SingleOrDefault(z => z.Id == id);
        }
        public ClientSitePoc GetClientSitePOCName(int id)
        {
            return _context.ClientSitePocs.Where(x => x.Id == id).SingleOrDefault();
        }
        public ClientSitePoc GetEmailPOC(int id)
        {
            return _context.ClientSitePocs
                .Where(x => x.Id == id).SingleOrDefault();
        }
        public KeyVehcileLogField GetIndividualType(int PersonType)
        {
            return _context.KeyVehcileLogFields.SingleOrDefault(z => z.Id == PersonType);
        }
        public List<KeyVehicleLog> GetKeyVehicleLogByIds(int[] ids)
        {
            return _context.KeyVehicleLogs.Where(z => ids.Contains(z.Id) && z.ClientSiteLogBook.ClientSite.IsActive == true)
                .Include(z => z.ClientSiteLogBook)
                .ThenInclude(z => z.ClientSite)
                .ToList();
        }

        public List<KeyVehicleLog> GetPOIAlert(string companyname, string individualname, int individualtype)
        {
            //return _context.KeyVehicleLogs.Where(z =>  z.CompanyName==companyname && z.PersonName==individualname && z.PersonType==individualtype && z.IsPOIAlert==true)
            // .Include(z => z.ClientSiteLogBook)
            //    .ThenInclude(z => z.ClientSite)
            //    .ToList();
            return _context.KeyVehicleLogs.Where(z => z.CompanyName == companyname && z.PersonName == individualname && z.PersonType == individualtype && z.PersonOfInterest != 0)
            .Include(z => z.ClientSiteLogBook)
               .ThenInclude(z => z.ClientSite)
               .ToList();

        }

        public void SaveKeyVehicleLog(KeyVehicleLog keyVehicleLog)
        {
            try
            {

                if (keyVehicleLog.Id == 0)
                {

                    _context.KeyVehicleLogs.Add(keyVehicleLog);
                    _context.SaveChanges();

                    /* update already existing CRM Company details for the keyVehicleLog for fix the issue(the company details are taking frm keyVehicleLog RC and other modules  ) */
                    if (keyVehicleLog.Website != string.Empty || keyVehicleLog.Email != string.Empty
                        || keyVehicleLog.CompanyABN != string.Empty || keyVehicleLog.CompanyLandline != string.Empty)
                    {
                        var CRMdetails = GetKeyVehicleLogs(keyVehicleLog.VehicleRego.Trim());
                        if (CRMdetails.Count != 0)
                        {
                            foreach (var kvp in CRMdetails)
                            {

                                kvp.Website = keyVehicleLog.Website;
                                kvp.Email = keyVehicleLog.Email;
                                kvp.CompanyABN = keyVehicleLog.CompanyABN;
                                kvp.CompanyLandline = keyVehicleLog.CompanyLandline;
                                _context.SaveChanges();
                            }

                        }


                    }




                }
                else
                {
                    var keyVehicleLogToUpdate = _context.KeyVehicleLogs.SingleOrDefault(x => x.Id == keyVehicleLog.Id);

                    keyVehicleLogToUpdate.InitialCallTime = keyVehicleLog.InitialCallTime;
                    keyVehicleLogToUpdate.EntryTime = keyVehicleLog.EntryTime;
                    keyVehicleLogToUpdate.SentInTime = keyVehicleLog.SentInTime;
                    keyVehicleLogToUpdate.ExitTime = keyVehicleLog.ExitTime;
                    keyVehicleLogToUpdate.TimeSlotNo = keyVehicleLog.TimeSlotNo;
                    keyVehicleLogToUpdate.PersonType = keyVehicleLog.PersonType;
                    keyVehicleLogToUpdate.VehicleRego = keyVehicleLog.VehicleRego;
                    keyVehicleLogToUpdate.CompanyName = keyVehicleLog.CompanyName;
                    keyVehicleLogToUpdate.Trailer1Rego = keyVehicleLog.Trailer1Rego;
                    keyVehicleLogToUpdate.Trailer2Rego = keyVehicleLog.Trailer2Rego;
                    keyVehicleLogToUpdate.Trailer3Rego = keyVehicleLog.Trailer3Rego;
                    keyVehicleLogToUpdate.Trailer4Rego = keyVehicleLog.Trailer4Rego;
                    keyVehicleLogToUpdate.Trailer5Rego = keyVehicleLog.Trailer5Rego;
                    keyVehicleLogToUpdate.Trailer6Rego = keyVehicleLog.Trailer6Rego;
                    keyVehicleLogToUpdate.Trailer7Rego = keyVehicleLog.Trailer7Rego;
                    keyVehicleLogToUpdate.Trailer8Rego = keyVehicleLog.Trailer8Rego;
                    keyVehicleLogToUpdate.PlateId = keyVehicleLog.PlateId;
                    keyVehicleLogToUpdate.TruckConfig = keyVehicleLog.TruckConfig;
                    keyVehicleLogToUpdate.KeyNo = keyVehicleLog.KeyNo;
                    keyVehicleLogToUpdate.PersonName = keyVehicleLog.PersonName;
                    keyVehicleLogToUpdate.MobileNumber = keyVehicleLog.MobileNumber;
                    keyVehicleLogToUpdate.TrailerType = keyVehicleLog.TrailerType;
                    keyVehicleLogToUpdate.InWeight = keyVehicleLog.InWeight;
                    keyVehicleLogToUpdate.OutWeight = keyVehicleLog.OutWeight;
                    keyVehicleLogToUpdate.TareWeight = keyVehicleLog.TareWeight;
                    keyVehicleLogToUpdate.MaxWeight = keyVehicleLog.MaxWeight;
                    keyVehicleLogToUpdate.Notes = keyVehicleLog.Notes;
                    keyVehicleLogToUpdate.Product = keyVehicleLog.Product;
                    keyVehicleLogToUpdate.EntryReason = keyVehicleLog.EntryReason;
                    keyVehicleLogToUpdate.ClientSitePocId = keyVehicleLog.ClientSitePocId;
                    keyVehicleLogToUpdate.ClientSiteLocationId = keyVehicleLog.ClientSiteLocationId;
                    keyVehicleLogToUpdate.MoistureDeduction = keyVehicleLog.MoistureDeduction;
                    keyVehicleLogToUpdate.RubbishDeduction = keyVehicleLog.RubbishDeduction;
                    keyVehicleLogToUpdate.DeductionPercentage = keyVehicleLog.DeductionPercentage;
                    keyVehicleLogToUpdate.IsTimeSlotNo = keyVehicleLog.IsTimeSlotNo;
                    keyVehicleLogToUpdate.Reels = keyVehicleLog.Reels;
                    keyVehicleLogToUpdate.CustomerRef = keyVehicleLog.CustomerRef;
                    keyVehicleLogToUpdate.Vwi = keyVehicleLog.Vwi;
                    keyVehicleLogToUpdate.Sender = keyVehicleLog.Sender;
                    keyVehicleLogToUpdate.IsSender = keyVehicleLog.IsSender;
                    keyVehicleLogToUpdate.PersonOfInterest = keyVehicleLog.PersonOfInterest;
                    keyVehicleLogToUpdate.IsBDM = keyVehicleLog.IsBDM;
                    if (keyVehicleLog.CRMId != null)
                    {
                        keyVehicleLogToUpdate.CRMId = keyVehicleLog.CRMId;
                        keyVehicleLogToUpdate.IndividualTitle = keyVehicleLog.IndividualTitle;
                        keyVehicleLogToUpdate.Gender = keyVehicleLog.Gender;
                        keyVehicleLogToUpdate.CompanyABN = keyVehicleLog.CompanyABN;
                        keyVehicleLogToUpdate.CompanyLandline = keyVehicleLog.CompanyLandline;
                        keyVehicleLogToUpdate.Email = keyVehicleLog.Email;
                        keyVehicleLogToUpdate.Website = keyVehicleLog.Website;
                        keyVehicleLogToUpdate.BDMList = keyVehicleLog.BDMList;

                    }

                    keyVehicleLogToUpdate.IsDocketNo = keyVehicleLog.IsDocketNo;
                    keyVehicleLogToUpdate.LoaderName = keyVehicleLog.LoaderName;
                    keyVehicleLogToUpdate.DispatchName = keyVehicleLog.DispatchName;

                    keyVehicleLogToUpdate.IsReels = keyVehicleLog.IsReels;
                    keyVehicleLogToUpdate.IsVWI = keyVehicleLog.IsVWI;
                    keyVehicleLogToUpdate.IsISOVIN = keyVehicleLog.IsISOVIN;
                    keyVehicleLogToUpdate.IsISO = keyVehicleLog.IsISO;
                    keyVehicleLogToUpdate.IsVin = keyVehicleLog.IsVin;
                    keyVehicleLogToUpdate.IsTrailerRego = keyVehicleLog.IsTrailerRego;
                    keyVehicleLogToUpdate.IsCarsStock = keyVehicleLog.IsCarsStock;
                    keyVehicleLogToUpdate.HasLoadVariation = keyVehicleLog.HasLoadVariation;
                    keyVehicleLogToUpdate.IsLoadVariationDuplicate = keyVehicleLog.IsLoadVariationDuplicate;
                    if (keyVehicleLog.CopiedFromKVLogId.HasValue)
                        keyVehicleLogToUpdate.CopiedFromKVLogId = keyVehicleLog.CopiedFromKVLogId;

                    keyVehicleLogToUpdate.Trailer1PlateId = keyVehicleLog.Trailer1PlateId;
                    keyVehicleLogToUpdate.Trailer2PlateId = keyVehicleLog.Trailer2PlateId;
                    keyVehicleLogToUpdate.Trailer3PlateId = keyVehicleLog.Trailer3PlateId;
                    keyVehicleLogToUpdate.Trailer4PlateId = keyVehicleLog.Trailer4PlateId;
                    keyVehicleLogToUpdate.Trailer5PlateId = keyVehicleLog.Trailer5PlateId;
                    keyVehicleLogToUpdate.Trailer6PlateId = keyVehicleLog.Trailer6PlateId;
                    keyVehicleLogToUpdate.Trailer7PlateId = keyVehicleLog.Trailer7PlateId;
                    keyVehicleLogToUpdate.Trailer8PlateId = keyVehicleLog.Trailer8PlateId;

                    keyVehicleLogToUpdate.ClientSitePocIdsVehicleLog = keyVehicleLog.ClientSitePocIdsVehicleLog;

                    keyVehicleLogToUpdate.EmailCompany = keyVehicleLog.EmailCompany;
                    keyVehicleLogToUpdate.Emailindividual = keyVehicleLog.Emailindividual;



                    _context.SaveChanges();
                }

                // if (keyVehicleLog.IsCarsStock.HasValue && keyVehicleLog.IsCarsStock.Value)
                // {
                //     List<string> CarBrands = new List<string>();
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer1Rego)) { CarBrands.Add(keyVehicleLog.Trailer1Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer2Rego)) { CarBrands.Add(keyVehicleLog.Trailer2Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer3Rego)) { CarBrands.Add(keyVehicleLog.Trailer3Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer4Rego)) { CarBrands.Add(keyVehicleLog.Trailer4Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer5Rego)) { CarBrands.Add(keyVehicleLog.Trailer5Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer6Rego)) { CarBrands.Add(keyVehicleLog.Trailer6Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer7Rego)) { CarBrands.Add(keyVehicleLog.Trailer7Rego.ToUpper().Trim()); }
                //     if (!string.IsNullOrEmpty(keyVehicleLog.Trailer8Rego)) { CarBrands.Add(keyVehicleLog.Trailer8Rego.ToUpper().Trim()); }

                //     if (CarBrands.Any())
                //     {
                //         foreach (var brand in CarBrands.Distinct().ToList())
                //         {
                //             var alreadyexists = _context.KeyVehcileLogFields.Where(x => x.TypeId == KvlFieldType.VehicleBrand && x.IsDeleted == false && x.Name.ToUpper() == brand.ToUpper()).FirstOrDefault();
                //             if (alreadyexists == null)
                //             {
                //                 KeyVehcileLogField kvlf = new KeyVehcileLogField()
                //                 {
                //                     TypeId = KvlFieldType.VehicleBrand,
                //                     IsDeleted = false,
                //                     Name = brand
                //                 };
                //                 _context.KeyVehcileLogFields.Add(kvlf);
                //             }
                //         }
                //         try
                //         {
                //             _context.SaveChanges();
                //         }
                //         catch (Exception)
                //         {

                //         }
                //     }
                // }

            }
            catch (Exception ex)
            {


            }

        }



        public void InsertPreviousLogBook(KeyVehicleLog keyVehicleLog)
        {
            try
            {
                /* this condition added for prevent duplicate kV p7 103 issue 30112023 dileep
                  If any Entity Instance tracking issue make the ForiegnKey null. Refer calling function.
                 */
                var checkifAlreadyExist = _context.KeyVehicleLogs.Where(x => x.InitialCallTime == keyVehicleLog.InitialCallTime
            && x.EntryTime == keyVehicleLog.EntryTime && x.SentInTime == keyVehicleLog.SentInTime && x.VehicleRego == keyVehicleLog.VehicleRego).AsNoTracking().ToList();
                if (checkifAlreadyExist.Count == 0)
                {
                    _context.KeyVehicleLogs.Add(keyVehicleLog);
                    _context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }


        public void SaveDocketSerialNo(int id, string serialNo)
        {
            var keyVehicleLog = _context.KeyVehicleLogs.SingleOrDefault(i => i.Id == id);
            if (keyVehicleLog != null)
            {
                keyVehicleLog.DocketSerialNo = serialNo;
                _context.SaveChanges();
            }
        }

        public void DeleteKeyVehicleLog(int id)
        {
            var keyVehicleLogToDelete = _context.KeyVehicleLogs.SingleOrDefault(i => i.Id == id);
            if (keyVehicleLogToDelete != null)
            {
                _context.Remove(keyVehicleLogToDelete);
                _context.SaveChanges();
            }
        }

        public void KeyVehicleLogQuickExit(int id, DateTime? ExitTimeLocal)
        {
            var keyVehicleLog = _context.KeyVehicleLogs.SingleOrDefault(x => x.Id == id);
            if (keyVehicleLog != null)
            {
                keyVehicleLog.ExitTime = ExitTimeLocal;
                _context.SaveChanges();
            }
        }

        public List<PatrolCarLog> GetPatrolCarLogs(int logBookId)
        {
            var result = _context.PatrolCarLogs
                .Where(z => z.ClientSiteLogBookId == logBookId)
                .Include(x => x.ClientSiteLogBook)
                .Include(x => x.ClientSitePatrolCar)
                .OrderBy(x=> x.ClientSitePatrolCar.Model)
                .ToList();

            return result;
        }

        public List<PatrolCarLog> GetPatrolCarLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate)
        {
            var result = _context.PatrolCarLogs
                .Where(z => z.ClientSiteLogBook.ClientSiteId == clientSiteId && z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate)
                .Include(x => x.ClientSiteLogBook)
                .Include(x => x.ClientSitePatrolCar)
                .OrderBy(x => x.ClientSitePatrolCar.Model)
                .ToList();

            return result;
        }

        public void SavePatrolCarLog(PatrolCarLog patrolCarLog)
        {
            if (patrolCarLog.Id == 0)
            {
                _context.PatrolCarLogs.Add(patrolCarLog);
            }
            else
            {
                var patrolCarDetailsToUpdate = _context.PatrolCarLogs.SingleOrDefault(x => x.Id == patrolCarLog.Id);
                patrolCarDetailsToUpdate.Mileage = patrolCarLog.Mileage;
            }
            _context.SaveChanges();
        }

        public void SavePatrolCarLogs(IEnumerable<PatrolCarLog> patrolCarLogs)
        {
            var patrolCarLogsToInsert = patrolCarLogs.Where(z => z.Id == 0);
            if (patrolCarLogsToInsert.Any())
            {
                _context.PatrolCarLogs.AddRange(patrolCarLogsToInsert);
                _context.SaveChanges();
            }
        }

        public List<ClientSiteCustomField> GetClientSiteCustomFields()
        {
            return _context.ClientSiteCustomFields
                .Where(x => x.ClientSite.IsActive == true)
                .Include(x => x.ClientSite)
                .ToList();
        }

        public List<ClientSiteCustomField> GetCustomFieldsByClientSiteId(int clientSiteId)
        {
            return _context.ClientSiteCustomFields.Where(z => z.ClientSiteId == clientSiteId).ToList();
        }

        public List<GuardLogin> GetLastLoginNew(int GuradId)
        {
            try
            {
                var guardLogins = _context.GuardLogins.Where(x => x.GuardId == GuradId);

                if (!guardLogins.Any())
                {
                    // No records found for the provided GuradId, return an empty list
                    return new List<GuardLogin>();
                }

                var lastLoginDate = guardLogins
                    .Select(x => x.LoginDate)
                    .Max(); // Find the maximum LoginDate

                var GuraLoginId = _context.GuardLogins
                    .Where(x => x.GuardId == GuradId && x.LoginDate.Date == lastLoginDate.Date)
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefault();

                if (GuraLoginId == null)
                {
                    // GuraLoginId is null, which means no corresponding record found, return an empty list
                    return new List<GuardLogin>();
                }

                var GuardLogGuraId = _context.GuardLogs.Where(x => x.GuardLoginId == GuraLoginId.Id);

                var LastEventLoginDate = GuardLogGuraId.Select(x => x.EventDateTime.Date)
            .OrderByDescending(EventDateTime => EventDateTime)
            .Take(5)
            .ToList();

                var result = _context.GuardLogins
     .Where(x => x.GuardId == GuradId)
     .Include(x => x.ClientSite)
     .OrderByDescending(x => x.LoginDate)
     .Take(5)
     .ToList();

                return result;
            }
            catch (Exception ex)
            {
                // Handle the exception here (log it, return a specific error response, etc.)
                // For now, we'll just return an empty list
                Console.WriteLine($"An error occurred: {ex.Message}");
                return new List<GuardLogin>();
            }
        }


        public List<LoginUserHistory> GetLastLoginUsingUserHistory(int GuardId)
        {
            var lastLogins = _context.LoginUserHistory
                .Where(x => x.GuardId == GuardId)
                .Select(l => new LoginUserHistory
                {
                    Id = l.Id,
                    LoginUserId = l.LoginUserId,
                    LoginTime = l.LoginTime,
                    IPAddress = l.IPAddress,
                    // Populate guard and site names if the GuardId and ClientSiteId are not null
                    guard = l.GuardId != 0 ? _context.Guards.FirstOrDefault(g => g.Id == l.GuardId).Name : string.Empty,
                    SiteName = l.ClientSiteId != 0 ? _context.ClientSites.FirstOrDefault(c => c.Id == l.ClientSiteId).Name : string.Empty
                })
                .OrderByDescending(x => x.LoginTime)
                .Take(5)
                .ToList();

            return lastLogins;
        }
        public int SaveClientSiteCustomFields(ClientSiteCustomField clientSiteCustomField)
        {
            if (clientSiteCustomField.Id == 0)
            {
                _context.ClientSiteCustomFields.Add(clientSiteCustomField);
            }
            else
            {
                var clientSiteCustomFieldToUpdate = _context.ClientSiteCustomFields.SingleOrDefault(x => x.Id == clientSiteCustomField.Id);
                if (clientSiteCustomFieldToUpdate != null)
                {
                    clientSiteCustomFieldToUpdate.Name = clientSiteCustomField.Name;
                    clientSiteCustomFieldToUpdate.TimeSlot = clientSiteCustomField.TimeSlot;
                }
            }
            _context.SaveChanges();
            return clientSiteCustomField.Id;
        }

        public void DeleteClientSiteCustomFields(int id)
        {
            var clientSiteCustomFieldToDelete = _context.ClientSiteCustomFields.SingleOrDefault(i => i.Id == id);
            if (clientSiteCustomFieldToDelete != null)
            {
                _context.Remove(clientSiteCustomFieldToDelete);
                _context.SaveChanges();
            }
        }

        public List<CustomFieldLog> GetCustomFieldLogs(int logBookId)
        {
            return _context.CustomFieldLogs
                .Include(z => z.ClientSiteCustomField)
                .Include(z => z.ClientSiteLogBook)
                .Where(x => x.ClientSiteLogBookId == logBookId)
                .ToList();
        }

        public List<CustomFieldLog> GetCustomFieldLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate)
        {
            return _context.CustomFieldLogs
                .Where(z => z.ClientSiteLogBook.ClientSiteId == clientSiteId && z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate)
                .Include(x => x.ClientSiteLogBook)
                .Include(x => x.ClientSiteCustomField)
                .ToList();
        }

        public void SaveCustomFieldLogs(List<CustomFieldLog> customFieldLogs)
        {
            foreach (var customFieldLog in customFieldLogs)
            {
                SaveCustomFieldLog(customFieldLog);
            }
        }

        /// <summary>
        /// Makes sure a logbook day has exactly one row per custom field configured for its
        /// site, creating only the ones that are missing.
        ///
        /// This replaces a check-then-act that duplicated the table. The old shape was
        /// "read the rows; if there are none, insert the whole set", spread across a read in
        /// ViewDataService - so two callers arriving at a logbook that had no rows yet (a
        /// guard opening the web logbook while the mobile app fetched the same site, i.e.
        /// shift changeover) both saw none and both inserted the full set.
        ///
        /// One statement instead, so the gap between deciding and inserting does not exist:
        /// SQL Server evaluates the NOT EXISTS and does the INSERT atomically, and a
        /// concurrent caller either sees the rows already there or is rejected by
        /// UX_CustomFieldLogs_Field_LogBook (DbScript/379). Also one round trip rather than
        /// one SaveChanges per field, which is what made a half-seeded logbook possible -
        /// and a half-seeded logbook was permanent, because the old code only seeded when it
        /// found NO rows at all.
        ///
        /// Idempotent by construction, so it is safe to call on every read: it covers
        /// logbooks created before this change, and fields added to a site mid-day.
        /// </summary>
        public void EnsureCustomFieldLogsExist(int clientSiteLogBookId, int clientSiteId)
        {
            if (clientSiteLogBookId <= 0 || clientSiteId <= 0)
                return;

            const string sql = @"
INSERT INTO dbo.CustomFieldLogs (CustomFieldId, ClientSiteLogBookId)
SELECT f.Id, @logBookId
FROM dbo.ClientSiteCustomFields AS f
WHERE f.ClientSiteId = @clientSiteId
  AND NOT EXISTS (
        SELECT 1
        FROM dbo.CustomFieldLogs AS l
        WHERE l.CustomFieldId = f.Id
          AND l.ClientSiteLogBookId = @logBookId);";

            try
            {
                _context.Database.ExecuteSqlRaw(sql,
                    new SqlParameter("@logBookId", clientSiteLogBookId),
                    new SqlParameter("@clientSiteId", clientSiteId));
            }
            catch (DbUpdateException)
            {
                /* Lost a race against another caller that inserted the same rows between the
                   NOT EXISTS and the INSERT. The rows the caller needs exist either way, so
                   this is the success case - swallowing it keeps a logbook open from failing
                   over a row somebody else already created. */
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                // Same race, surfaced as the raw unique-key violation from DbScript/379.
            }
        }

        public void SaveCustomFieldLog(CustomFieldLog customFieldLog)
        {
            if (customFieldLog.Id == 0)
            {
                _context.CustomFieldLogs.Add(customFieldLog);
            }
            else
            {
                var customFieldLogToUpdate = _context.CustomFieldLogs.SingleOrDefault(x => x.Id == customFieldLog.Id);
                if (customFieldLogToUpdate != null)
                {
                    customFieldLogToUpdate.DayValue = customFieldLog.DayValue;
                }
            }
            _context.SaveChanges();
        }

        public List<string> GetVehicleRegos(string regoStart = null)
        {
            return _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.VehicleRego) &&
                                z.VehicleRego.Substring(0, regoStart.Length).ToLower() == regoStart.ToLower()))
                .Select(z => z.VehicleRego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
        }
        /// <summary>
        /// Distinct visitor-profile regos containing <paramref name="searchTerm"/>, capped in SQL.
        /// Used by the Audit Site Log rego filter, which used to receive all ~40k regos.
        /// </summary>
        public List<string> SearchVehicleRegos(string searchTerm, int maxResults)
        {
            return _context.KeyVehicleLogVisitorProfiles
                .Where(z => !string.IsNullOrEmpty(z.VehicleRego) &&
                            (string.IsNullOrEmpty(searchTerm) || z.VehicleRego.Contains(searchTerm)))
                .Select(z => z.VehicleRego)
                .Distinct()
                .OrderBy(z => z)
                .Take(maxResults)
                .ToList();
        }

        /// <summary>
        /// One page of visitor profiles for the Audit Site Log grid (DataTables server-side mode).
        /// Filtering, sorting and paging all run in SQL. Previously every profile (~57k, with the
        /// full KeyVehicleLog attached) was loaded and sent to the browser on each page load.
        /// </summary>
        public List<KeyVehicleLogVisitorProfileRow> GetKeyVehicleLogVisitorProfilesPage(string truckRego, string poi, string searchTerm,
            string sortBy, bool sortDescending, int start, int length, out int totalCount, out int filteredCount)
        {
            var details = _context.KeyVehicleLogVisitorPersonalDetails.AsNoTracking();
            totalCount = details.Count();

            if (!string.IsNullOrEmpty(truckRego))
                details = details.Where(z => z.KeyVehicleLogProfile.VehicleRego == truckRego);

            // Same rules the grid used to compute in memory: POI wins, then BDM (needs a BDM list), then Supplier
            switch (poi)
            {
                case "POI":
                    details = details.Where(z => z.PersonOfInterest != null);
                    break;
                case "BDM":
                    details = details.Where(z => z.PersonOfInterest == null && z.IsBDM && z.BDMList != null);
                    break;
                case "Supplier":
                    details = details.Where(z => z.PersonOfInterest == null && !z.IsBDM);
                    break;
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                details = details.Where(z => z.KeyVehicleLogProfile.VehicleRego.Contains(term) ||
                                             z.CompanyName.Contains(term) ||
                                             z.PersonName.Contains(term) ||
                                             _context.KeyVehicleLogs.Any(k => k.Id == z.KeyVehicleLogProfile.CreatedLogId &&
                                                                              k.ClientSiteLogBook.ClientSite.IsActive &&
                                                                              k.ClientSiteLogBook.ClientSite.Name.Contains(term)));
            }

            filteredCount = details.Count();

            /* Step 1: sort and page over narrow key columns only. Sorting the full row (Notes is
               varchar(4096), plus trailers/product) made SQL Server ask for a memory grant big
               enough that the query sat in RESOURCE_SEMAPHORE waiting for it. */
            var keys = details.Select(z => new
            {
                z.Id,
                z.KeyVehicleLogProfile.VehicleRego,
                z.CompanyName,
                PoiOrBdm = z.PersonOfInterest != null ? "POI"
                    : (z.IsBDM && z.BDMList != null) ? "BDM"
                    : !z.IsBDM ? "Supplier"
                    : null,
            });

            var orderedIds = ((sortBy, sortDescending) switch
            {
                ("poi", false) => keys.OrderBy(z => z.PoiOrBdm).ThenBy(z => z.Id),
                ("poi", true) => keys.OrderByDescending(z => z.PoiOrBdm).ThenBy(z => z.Id),
                ("company", false) => keys.OrderBy(z => z.CompanyName).ThenBy(z => z.Id),
                ("company", true) => keys.OrderByDescending(z => z.CompanyName).ThenBy(z => z.Id),
                (_, true) => keys.OrderByDescending(z => z.VehicleRego).ThenBy(z => z.Id),
                _ => keys.OrderBy(z => z.VehicleRego).ThenBy(z => z.Id),
            }).Select(z => z.Id).Skip(Math.Max(start, 0));

            if (length > 0)
                orderedIds = orderedIds.Take(length);

            var pageIds = orderedIds.ToList();
            if (pageIds.Count == 0)
                return new List<KeyVehicleLogVisitorProfileRow>();

            // Step 2: the display columns for just this page's ids
            var rowsById = _context.KeyVehicleLogVisitorPersonalDetails.AsNoTracking()
                .Where(z => pageIds.Contains(z.Id))
                .Select(z => new KeyVehicleLogVisitorProfileRow
                {
                    Id = z.Id,
                    VehicleRego = z.KeyVehicleLogProfile.VehicleRego,
                    PlateId = z.KeyVehicleLogProfile.PlateId,
                    PoiOrBdm = z.PersonOfInterest != null ? "POI"
                        : (z.IsBDM && z.BDMList != null) ? "BDM"
                        : !z.IsBDM ? "Supplier"
                        : null,
                    CompanyName = z.CompanyName,
                    PersonName = z.PersonName,
                    PersonType = z.PersonType,
                    CreatedLogId = z.KeyVehicleLogProfile.CreatedLogId,
                    TruckConfig = z.KeyVehicleLogProfile.TruckConfig,
                    TrailerType = z.KeyVehicleLogProfile.TrailerType,
                    Trailer1Rego = z.KeyVehicleLogProfile.Trailer1Rego,
                    Trailer2Rego = z.KeyVehicleLogProfile.Trailer2Rego,
                    Trailer3Rego = z.KeyVehicleLogProfile.Trailer3Rego,
                    Trailer4Rego = z.KeyVehicleLogProfile.Trailer4Rego,
                    MobileNumber = z.KeyVehicleLogProfile.MobileNumber,
                    Product = z.KeyVehicleLogProfile.Product,
                    EntryReason = z.KeyVehicleLogProfile.EntryReason,
                    Notes = z.KeyVehicleLogProfile.Notes,
                })
                .ToDictionary(z => z.Id);

            /* Site name via a separate lookup: CreatedLogId is a required FK in the model, so
               navigating through it inner-joins KeyVehicleLogs and silently drops profiles whose
               creating log no longer exists. Only active sites are shown, as before. */
            var logIds = rowsById.Values.Select(z => z.CreatedLogId).Where(z => z > 0).Distinct().ToList();
            var siteByLogId = _context.KeyVehicleLogs.AsNoTracking()
                .Where(k => logIds.Contains(k.Id) && k.ClientSiteLogBook.ClientSite.IsActive)
                .Select(k => new { k.Id, k.ClientSiteLogBook.ClientSite.Name })
                .ToDictionary(k => k.Id, k => k.Name);
            foreach (var row in rowsById.Values)
                row.ClientSite = siteByLogId.TryGetValue(row.CreatedLogId, out var siteName) ? siteName : null;

            return pageIds.Where(rowsById.ContainsKey).Select(id => rowsById[id]).ToList();
        }

        public List<string> GetVehicleRegosForKVL(string regoStart = null)
        {
            return _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.VehicleRego) &&
                                z.VehicleRego.Contains(regoStart)))
                .Select(z => z.VehicleRego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
        }
        public List<string> GetClientSiteSearch(string clientSiteNew = null)
        {
            return _context.ClientSites
                .Where(z => string.IsNullOrEmpty(clientSiteNew) ||
                            (!string.IsNullOrEmpty(z.Name) &&
                                z.Name.Contains(clientSiteNew)))
                .Select(z => z.Name)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
        }
        ////trailer changes New change for Add rigo without plate number 21032024 dileep start*//
        public List<string> GetTrailerRegosForKVL(string regoStart = null)
        {
            var newList = new List<string>();
            var trailerRego = _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.VehicleRego) &&
                                z.VehicleRego.Contains(regoStart)))
                .Select(z => z.VehicleRego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();


            var trailer1Rego = _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.Trailer1Rego) &&
                                z.Trailer1Rego.Contains(regoStart)))
                .Select(z => z.Trailer1Rego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
            var trailer2Rego = _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.Trailer2Rego) &&
                                z.Trailer2Rego.Contains(regoStart)))
                .Select(z => z.Trailer2Rego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
            var trailer3Rego = _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.Trailer3Rego) &&
                                z.Trailer3Rego.Contains(regoStart)))
                .Select(z => z.Trailer3Rego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
            var trailer4Rego = _context.KeyVehicleLogVisitorProfiles
               .Where(z => string.IsNullOrEmpty(regoStart) ||
                           (!string.IsNullOrEmpty(z.Trailer4Rego) &&
                               z.Trailer4Rego.Contains(regoStart)))
               .Select(z => z.Trailer4Rego)
               .Distinct()
               .OrderBy(z => z)
               .ToList();

            var trailer5Rego = _context.KeyVehicleLogVisitorProfiles
               .Where(z => string.IsNullOrEmpty(regoStart) ||
                           (!string.IsNullOrEmpty(z.Trailer5Rego) &&
                               z.Trailer5Rego.Contains(regoStart)))
               .Select(z => z.Trailer5Rego)
               .Distinct()
               .OrderBy(z => z)
               .ToList();

            var trailer6Rego = _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.Trailer6Rego) &&
                                z.Trailer6Rego.Contains(regoStart)))
                .Select(z => z.Trailer6Rego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
            var trailer7Rego = _context.KeyVehicleLogVisitorProfiles
                .Where(z => string.IsNullOrEmpty(regoStart) ||
                            (!string.IsNullOrEmpty(z.Trailer7Rego) &&
                                z.Trailer7Rego.Contains(regoStart)))
                .Select(z => z.Trailer7Rego)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
            var trailer8Rego = _context.KeyVehicleLogVisitorProfiles
               .Where(z => string.IsNullOrEmpty(regoStart) ||
                           (!string.IsNullOrEmpty(z.Trailer8Rego) &&
                               z.Trailer8Rego.Contains(regoStart)))
               .Select(z => z.Trailer8Rego)
               .Distinct()
               .OrderBy(z => z)
               .ToList();

            newList.AddRange(trailerRego);
            newList.AddRange(trailer1Rego);
            newList.AddRange(trailer2Rego);
            newList.AddRange(trailer3Rego);
            newList.AddRange(trailer4Rego);
            newList.AddRange(trailer5Rego);
            newList.AddRange(trailer6Rego);
            newList.AddRange(trailer7Rego);
            newList.AddRange(trailer8Rego);
            return newList.Distinct().OrderBy(s => s.FirstOrDefault()).ToList();
        }
        ////taliler changes New change for Add rigo without plate number 21032024 dileep end*//

        public List<string> GetTrailerCarsRegosForKVL(string brandStart = null)
        {
            var newList = new List<string>();
            var CarBrands = _context.KeyVehcileLogFields.Where(x => x.TypeId == KvlFieldType.VehicleBrand &&
                            (string.IsNullOrEmpty(brandStart) || (!string.IsNullOrEmpty(x.Name) && x.Name.Contains(brandStart))) && x.IsDeleted == false)
                            .Select(z => z.Name).ToList();
            newList.AddRange(CarBrands);
            return newList.Distinct().OrderBy(s => s.FirstOrDefault()).ToList();
        }

        public List<string> GetCompanyNames(string companyNameStart)
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Where(x => !string.IsNullOrEmpty(x.CompanyName) && x.CompanyName.Substring(0, companyNameStart.Length).ToLower() == companyNameStart.ToLower())
                .Select(x => x.CompanyName)
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }

        public List<string> GetSenderNames(string senderNameStart)
        {
            return _context.KeyVehicleLogs
                .Where(x => !string.IsNullOrEmpty(x.Sender) && x.Sender.Substring(0, senderNameStart.Length).ToLower() == senderNameStart.ToLower())
                .Select(x => x.Sender)
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }

        public KeyVehicleLogVisitorPersonalDetail GetKeyVehicleLogProfileWithPersonalDetails(int id)
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Include(z => z.KeyVehicleLogProfile)
                .SingleOrDefault(z => z.Id == id);
        }

        public KeyVehicleLogProfile GetKeyVehicleLogVisitorProfile(string truckRego)
        {
            return _context.KeyVehicleLogVisitorProfiles
                            .SingleOrDefault(z => z.VehicleRego == truckRego);
        }
        public KeyVehicleLogProfile GetKeyVehicleLogVisitorProfileUsingTrailerRigo(
            string TrailerRigo1, string TrailerRigo2, string TrailerRigo3, string TrailerRigo4,
            string TrailerRigo5, string TrailerRigo6, string TrailerRigo7, string TrailerRigo8,
            int? TrailerRigo1Id, int? TrailerRigo2Id, int? TrailerRigo3Id, int? TrailerRigo4Id,
            int? TrailerRigo5Id, int? TrailerRigo6Id, int? TrailerRigo7Id, int? TrailerRigo8Id)
        {
            return _context.KeyVehicleLogVisitorProfiles
            .SingleOrDefault(z => z.Trailer1Rego == TrailerRigo1
            && z.Trailer2Rego == TrailerRigo2 && z.Trailer3Rego == TrailerRigo3 && z.Trailer4Rego == TrailerRigo4
            && z.Trailer5Rego == TrailerRigo5 && z.Trailer6Rego == TrailerRigo6 && z.Trailer7Rego == TrailerRigo7 && z.Trailer8Rego == TrailerRigo8
            && z.Trailer1PlateId == TrailerRigo1Id && z.Trailer2PlateId == TrailerRigo2Id && z.Trailer3PlateId == TrailerRigo3Id && z.Trailer4PlateId == TrailerRigo4Id
            && z.Trailer5PlateId == TrailerRigo5Id && z.Trailer6PlateId == TrailerRigo6Id && z.Trailer7PlateId == TrailerRigo7Id && z.Trailer8PlateId == TrailerRigo8Id
            );
        }

        public List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetails(string truckRego)
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Include(z => z.KeyVehicleLogProfile)
                .Where(z => string.IsNullOrEmpty(truckRego) || string.Equals(z.KeyVehicleLogProfile.VehicleRego, truckRego))
                .ToList();
        }

        public List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetailsUsingTrailerRego(
            string trailerRego1, string trailerRego2, string trailerRego3, string trailerRego4,
            string trailerRego5, string trailerRego6, string trailerRego7, string trailerRego8,
            int? trailerRego1Id, int? trailerRego2Id, int? trailerRego3Id, int? trailerRego4Id,
            int? trailerRego5Id, int? trailerRego6Id, int? trailerRego7Id, int? trailerRego8Id
            )
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Include(z => z.KeyVehicleLogProfile)
                .Where(z => z.KeyVehicleLogProfile.Trailer1Rego == trailerRego1
                  && (z.KeyVehicleLogProfile.Trailer2Rego == trailerRego2)
                  && (z.KeyVehicleLogProfile.Trailer3Rego == trailerRego3)
                  && (z.KeyVehicleLogProfile.Trailer4Rego == trailerRego4)
                  && (z.KeyVehicleLogProfile.Trailer5Rego == trailerRego5)
                  && (z.KeyVehicleLogProfile.Trailer6Rego == trailerRego6)
                  && (z.KeyVehicleLogProfile.Trailer7Rego == trailerRego7)
                  && (z.KeyVehicleLogProfile.Trailer8Rego == trailerRego8)
                  && z.KeyVehicleLogProfile.Trailer1PlateId == trailerRego1Id
                  && z.KeyVehicleLogProfile.Trailer2PlateId == trailerRego2Id
                  && z.KeyVehicleLogProfile.Trailer3PlateId == trailerRego3Id
                  && z.KeyVehicleLogProfile.Trailer4PlateId == trailerRego4Id
                )
                .ToList();
        }

        public List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetails(string truckRego, string personName)
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Where(z => string.Equals(z.KeyVehicleLogProfile.VehicleRego, truckRego) && string.Equals(z.PersonName, personName))
                .ToList();
        }

        public List<KeyVehicleLogVisitorPersonalDetail> GetPOIListFromVisitorPersonalDetails()
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                 .Include(z => z.KeyVehicleLogProfile)
                .Where(z => z.PersonOfInterest != null).ToList();
        }

        public List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetailsWithIndividualType(int individualtype)
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Include(z => z.KeyVehicleLogProfile)
                .Where(z => z.PersonType == individualtype)
                .ToList();
        }
        public int SaveKeyVehicleLogProfileWithPersonalDetail(KeyVehicleLogVisitorPersonalDetail kvlVisitorPersonalDetail)
        {
            kvlVisitorPersonalDetail.ProfileId = SaveKeyVehicleLogProfile(kvlVisitorPersonalDetail.KeyVehicleLogProfile);
            SaveKeyVehicleLogVisitorPersonalDetail(kvlVisitorPersonalDetail);
            return kvlVisitorPersonalDetail.ProfileId;
        }

        public int SaveKeyVehicleLogProfileWithPersonalDetailForTrailer(KeyVehicleLogVisitorPersonalDetail kvlVisitorPersonalDetail)
        {
            kvlVisitorPersonalDetail.ProfileId = SaveKeyVehicleLogProfileForTrailer(kvlVisitorPersonalDetail.KeyVehicleLogProfile);
            SaveKeyVehicleLogVisitorPersonalDetail(kvlVisitorPersonalDetail);
            return kvlVisitorPersonalDetail.ProfileId;
        }


        public int SaveKeyVehicleLogVisitorPersonalDetail(KeyVehicleLogVisitorPersonalDetail keyVehicleLogVisitorPersonalDetail)
        {
            var kvlPersonalDetailsToDb = _context.KeyVehicleLogVisitorPersonalDetails
                                            .SingleOrDefault(z => z.Id == keyVehicleLogVisitorPersonalDetail.Id) ??
                                            new KeyVehicleLogVisitorPersonalDetail();

            kvlPersonalDetailsToDb.ProfileId = keyVehicleLogVisitorPersonalDetail.ProfileId;
            kvlPersonalDetailsToDb.CompanyName = keyVehicleLogVisitorPersonalDetail.CompanyName;
            kvlPersonalDetailsToDb.PersonName = keyVehicleLogVisitorPersonalDetail.PersonName;
            kvlPersonalDetailsToDb.PersonType = keyVehicleLogVisitorPersonalDetail.PersonType;
            kvlPersonalDetailsToDb.PersonOfInterest = keyVehicleLogVisitorPersonalDetail.PersonOfInterest;
            kvlPersonalDetailsToDb.CompanyLandline = keyVehicleLogVisitorPersonalDetail.CompanyLandline;
            kvlPersonalDetailsToDb.DiverPersonalPhoneNumber = keyVehicleLogVisitorPersonalDetail.DiverPersonalPhoneNumber;
            if (keyVehicleLogVisitorPersonalDetail.PersonOfInterest != null || keyVehicleLogVisitorPersonalDetail.POIId != null)
            {
                string imagepath = "~/images/ziren.png";
                kvlPersonalDetailsToDb.POIImage = keyVehicleLogVisitorPersonalDetail.POIImage;
            }
            kvlPersonalDetailsToDb.IsBDM = keyVehicleLogVisitorPersonalDetail.IsBDM;
            if (keyVehicleLogVisitorPersonalDetail.CRMId != null)
            {
                kvlPersonalDetailsToDb.CRMId = keyVehicleLogVisitorPersonalDetail.CRMId;
                kvlPersonalDetailsToDb.IndividualTitle = keyVehicleLogVisitorPersonalDetail.IndividualTitle;
                kvlPersonalDetailsToDb.Gender = keyVehicleLogVisitorPersonalDetail.Gender;
                kvlPersonalDetailsToDb.CompanyABN = keyVehicleLogVisitorPersonalDetail.CompanyABN;
                kvlPersonalDetailsToDb.CompanyLandline = keyVehicleLogVisitorPersonalDetail.CompanyLandline;
                kvlPersonalDetailsToDb.Email = keyVehicleLogVisitorPersonalDetail.Email;
                kvlPersonalDetailsToDb.Website = keyVehicleLogVisitorPersonalDetail.Website;
                kvlPersonalDetailsToDb.BDMList = keyVehicleLogVisitorPersonalDetail.BDMList;


            }
            kvlPersonalDetailsToDb.POIId = keyVehicleLogVisitorPersonalDetail.POIId;
            if (kvlPersonalDetailsToDb.Id == 0)
            {
                _context.KeyVehicleLogVisitorPersonalDetails.Add(kvlPersonalDetailsToDb);
            }

            _context.SaveChanges();

            return kvlPersonalDetailsToDb.Id;
        }

        public void SaveKeyVehicleLogProfileNotes(string truckRego, string notes)
        {
            var profileDetailsInDb = _context.KeyVehicleLogVisitorProfiles.SingleOrDefault(z => z.VehicleRego == truckRego);
            if (profileDetailsInDb != null && !string.IsNullOrWhiteSpace(notes))
            {
                var newNoteWithDate = $"{DateTime.Now.ToString("dd/MM/yyyy HH:mm")} - {notes.Trim()}";
                profileDetailsInDb.Notes = string.IsNullOrWhiteSpace(profileDetailsInDb.Notes)
                    ? newNoteWithDate
                    : $"{newNoteWithDate}\r\n{profileDetailsInDb.Notes}";
                _context.SaveChanges();
            }
        }

        public void SaveKeyVehicleLogProfileNotesByTrailerRiog(string Trailer1Rego, string Trailer2Rego, string Trailer3Rego, string Trailer4Rego, string Trailer5Rego, string Trailer6Rego, string Trailer7Rego, string Trailer8Rego,
            int? Trailer1PlateId, int? Trailer2PlateId, int? Trailer3PlateId, int? Trailer4PlateId, int? Trailer5PlateId, int? Trailer6PlateId, int? Trailer7PlateId, int? Trailer8PlateId,
            string notes)
        {
            var profileDetailsInDb = _context.KeyVehicleLogVisitorProfiles.SingleOrDefault(z => z.Trailer1Rego == Trailer1Rego
            && z.Trailer2Rego == Trailer2Rego && z.Trailer3Rego == Trailer3Rego && z.Trailer4Rego == Trailer4Rego && z.Trailer5Rego == Trailer5Rego && z.Trailer6Rego == Trailer6Rego && z.Trailer7Rego == Trailer7Rego && z.Trailer8Rego == Trailer8Rego
            && z.Trailer1PlateId == Trailer1PlateId && z.Trailer2PlateId == Trailer2PlateId && z.Trailer3PlateId == Trailer3PlateId && z.Trailer4PlateId == Trailer4PlateId && z.Trailer5PlateId == Trailer5PlateId && z.Trailer6PlateId == Trailer6PlateId && z.Trailer7PlateId == Trailer7PlateId && z.Trailer8PlateId == Trailer8PlateId
            );
            if (profileDetailsInDb != null && !string.IsNullOrWhiteSpace(notes))
            {
                var newNoteWithDate = $"{DateTime.Now.ToString("dd/MM/yyyy HH:mm")} - {notes.Trim()}";
                profileDetailsInDb.Notes = string.IsNullOrWhiteSpace(profileDetailsInDb.Notes)
                    ? newNoteWithDate
                    : $"{newNoteWithDate}\r\n{profileDetailsInDb.Notes}";
                _context.SaveChanges();
            }
        }

        public void DeleteKeyVehicleLogPersonalDetails(int id)
        {
            var kvlPersonalDetailsToDelete = _context.KeyVehicleLogVisitorPersonalDetails.SingleOrDefault(x => x.Id == id);
            if (kvlPersonalDetailsToDelete != null)
            {
                _context.KeyVehicleLogVisitorPersonalDetails.Remove(kvlPersonalDetailsToDelete);

                var personalDetailsCount = _context.KeyVehicleLogVisitorPersonalDetails.Count(x => x.ProfileId == kvlPersonalDetailsToDelete.ProfileId);
                if (personalDetailsCount == 1)
                {
                    var kvlProfileToDelete = _context.KeyVehicleLogVisitorProfiles.SingleOrDefault(x => x.Id == kvlPersonalDetailsToDelete.ProfileId);
                    if (kvlProfileToDelete != null)
                    {
                        _context.KeyVehicleLogVisitorProfiles.Remove(kvlProfileToDelete);
                    }
                }

                _context.SaveChanges();
            }
        }

        public List<KeyVehcileLogField> GetKeyVehicleLogFields(bool includeDeleted = false)
        {
            return _context.KeyVehcileLogFields
                .Where(x => includeDeleted || !x.IsDeleted)
                .OrderBy(x => x.TypeId)
                .ThenBy(x => x.Name)
                .ToList();
        }

        public List<TrailerDeatilsViewModel> GetKeyVehicleLogProfileDetails(string pattern)
        {
            var param1 = new SqlParameter();
            param1.ParameterName = "@pattern";
            param1.SqlDbType = SqlDbType.VarChar;
            param1.SqlValue = pattern;
            return _context.TrailerDeatilsViewModel.FromSqlRaw($"EXEC sp_GetTrailerDetailsUsingSearchQuery @pattern", param1).ToList();
        }

        public List<KeyVehcileLogField> GetKeyVehicleLogFieldsByType(KvlFieldType type)
        {
            return GetKeyVehicleLogFields()
                .Where(x => x.TypeId == type)
                .OrderBy(x => x.Name)
                .ToList();
        }

        public void SaveKeyVehicleLogField(KeyVehcileLogField keyVehcileLogField)
        {
            if (keyVehcileLogField.Id == -1)
            {
                keyVehcileLogField.Id = 0;
                _context.KeyVehcileLogFields.Add(keyVehcileLogField);
            }
            else
            {
                var kvlFieldToUpdate = _context.KeyVehcileLogFields.SingleOrDefault(x => x.Id == keyVehcileLogField.Id);
                if (kvlFieldToUpdate != null)
                {
                    kvlFieldToUpdate.Name = keyVehcileLogField.Name;
                    kvlFieldToUpdate.TypeId = keyVehcileLogField.TypeId;
                    kvlFieldToUpdate.IsDeleted = keyVehcileLogField.IsDeleted;
                }
            }
            _context.SaveChanges();
        }

        public void DeleteKeyVehicleLogField(int id)
        {
            var kvlFieldToDelete = _context.KeyVehcileLogFields.SingleOrDefault(x => x.Id == id);
            if (kvlFieldToDelete != null)
                kvlFieldToDelete.IsDeleted = true;
            _context.SaveChanges();
        }

        public List<KeyVehicleLogAuditHistory> GetAuditHistory(int id)
        {
            return _context.KeyVehicleLogAuditHistory
                .Where(z => z.ProfileId == id)
                .Include(z => z.GuardLogin)
                .ThenInclude(z => z.Guard)
                .ToList();
        }

        public void SaveKeyVehicleLogAuditHistory(KeyVehicleLogAuditHistory keyVehicleLogAuditHistory)
        {
            if (keyVehicleLogAuditHistory != null)
            {
                _context.KeyVehicleLogAuditHistory.Add(keyVehicleLogAuditHistory);
                _context.SaveChanges();
            }
        }

        private int SaveKeyVehicleLogProfile(KeyVehicleLogProfile keyVehicleLogProfile)
        {
            var kvlProfileToDb = _context.KeyVehicleLogVisitorProfiles.SingleOrDefault(z => z.VehicleRego == keyVehicleLogProfile.VehicleRego) ?? new KeyVehicleLogProfile();
            kvlProfileToDb.VehicleRego = keyVehicleLogProfile.VehicleRego;
            kvlProfileToDb.Trailer1Rego = keyVehicleLogProfile.Trailer1Rego;
            kvlProfileToDb.Trailer2Rego = keyVehicleLogProfile.Trailer2Rego;
            kvlProfileToDb.Trailer3Rego = keyVehicleLogProfile.Trailer3Rego;
            kvlProfileToDb.Trailer4Rego = keyVehicleLogProfile.Trailer4Rego;
            kvlProfileToDb.TruckConfig = keyVehicleLogProfile.TruckConfig;
            kvlProfileToDb.TrailerType = keyVehicleLogProfile.TrailerType;
            kvlProfileToDb.MaxWeight = keyVehicleLogProfile.MaxWeight;
            kvlProfileToDb.MobileNumber = keyVehicleLogProfile.MobileNumber;
            kvlProfileToDb.Product = keyVehicleLogProfile.Product;
            kvlProfileToDb.EntryReason = keyVehicleLogProfile.EntryReason;
            kvlProfileToDb.CreatedLogId = keyVehicleLogProfile.CreatedLogId;
            kvlProfileToDb.PlateId = keyVehicleLogProfile.PlateId;
            kvlProfileToDb.Sender = keyVehicleLogProfile.Sender;
            kvlProfileToDb.IsSender = keyVehicleLogProfile.IsSender;
            kvlProfileToDb.Notes = keyVehicleLogProfile.Notes;
            kvlProfileToDb.Trailer1PlateId = keyVehicleLogProfile.Trailer1PlateId;
            kvlProfileToDb.Trailer2PlateId = keyVehicleLogProfile.Trailer2PlateId;
            kvlProfileToDb.Trailer3PlateId = keyVehicleLogProfile.Trailer3PlateId;
            kvlProfileToDb.Trailer4PlateId = keyVehicleLogProfile.Trailer3PlateId;

            if (kvlProfileToDb.Id == 0)
            {
                _context.KeyVehicleLogVisitorProfiles.Add(kvlProfileToDb);
            }

            _context.SaveChanges();

            return kvlProfileToDb.Id;
        }

        private int SaveKeyVehicleLogProfileForTrailer(KeyVehicleLogProfile keyVehicleLogProfile)
        {
            var kvlProfileToDb = _context.KeyVehicleLogVisitorProfiles.SingleOrDefault(z => (z.Trailer1Rego == keyVehicleLogProfile.Trailer1Rego)
            && (z.Trailer2Rego == keyVehicleLogProfile.Trailer2Rego)
            && (z.Trailer3Rego == keyVehicleLogProfile.Trailer3Rego)
            && (z.Trailer4Rego == keyVehicleLogProfile.Trailer4Rego)
            && (z.Trailer1PlateId == keyVehicleLogProfile.Trailer1PlateId)
            && (z.Trailer2PlateId == keyVehicleLogProfile.Trailer2PlateId)
            && (z.Trailer3PlateId == keyVehicleLogProfile.Trailer3PlateId)
            && (z.Trailer4PlateId == keyVehicleLogProfile.Trailer4PlateId)
            ) ?? new KeyVehicleLogProfile();
            kvlProfileToDb.VehicleRego = keyVehicleLogProfile.VehicleRego;
            kvlProfileToDb.Trailer1Rego = keyVehicleLogProfile.Trailer1Rego;
            kvlProfileToDb.Trailer2Rego = keyVehicleLogProfile.Trailer2Rego;
            kvlProfileToDb.Trailer3Rego = keyVehicleLogProfile.Trailer3Rego;
            kvlProfileToDb.Trailer4Rego = keyVehicleLogProfile.Trailer4Rego;
            kvlProfileToDb.TruckConfig = keyVehicleLogProfile.TruckConfig;
            kvlProfileToDb.TrailerType = keyVehicleLogProfile.TrailerType;
            kvlProfileToDb.MaxWeight = keyVehicleLogProfile.MaxWeight;
            kvlProfileToDb.MobileNumber = keyVehicleLogProfile.MobileNumber;
            kvlProfileToDb.Product = keyVehicleLogProfile.Product;
            kvlProfileToDb.EntryReason = keyVehicleLogProfile.EntryReason;
            kvlProfileToDb.CreatedLogId = keyVehicleLogProfile.CreatedLogId;
            kvlProfileToDb.PlateId = keyVehicleLogProfile.PlateId;
            kvlProfileToDb.Sender = keyVehicleLogProfile.Sender;
            kvlProfileToDb.IsSender = keyVehicleLogProfile.IsSender;
            kvlProfileToDb.Notes = keyVehicleLogProfile.Notes;
            kvlProfileToDb.Trailer1PlateId = keyVehicleLogProfile.Trailer1PlateId;
            kvlProfileToDb.Trailer2PlateId = keyVehicleLogProfile.Trailer2PlateId;
            kvlProfileToDb.Trailer3PlateId = keyVehicleLogProfile.Trailer3PlateId;
            kvlProfileToDb.Trailer4PlateId = keyVehicleLogProfile.Trailer4PlateId;

            if (kvlProfileToDb.Id == 0)
            {
                _context.KeyVehicleLogVisitorProfiles.Add(kvlProfileToDb);
            }

            _context.SaveChanges();

            return kvlProfileToDb.Id;
        }
        public List<CompanyDetails> GetCompanyDetails()
        {
            return _context.CompanyDetails.ToList();
        }

        //To Update keyvehiclelog
        public void EditRadioChecklistEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity)
        {
            try
            {
                if (clientSiteActivity.Id == 0)
                {

                    _context.ClientSiteRadioChecksActivityStatus.Add(new ClientSiteRadioChecksActivityStatus()
                    {
                        ClientSiteId = clientSiteActivity.ClientSiteId,
                        GuardId = clientSiteActivity.GuardId,
                        LastIRCreatedTime = clientSiteActivity.LastIRCreatedTime,
                        LastKVCreatedTime = clientSiteActivity.LastKVCreatedTime,
                        LastLBCreatedTime = clientSiteActivity.LastLBCreatedTime,
                        GuardLoginTime = clientSiteActivity.GuardLoginTime,
                        GuardLogoutTime = clientSiteActivity.GuardLogoutTime,
                        IRId = clientSiteActivity.IRId,
                        KVId = clientSiteActivity.KVId,
                        LBId = clientSiteActivity.LBId,
                        ActivityType = clientSiteActivity.ActivityType,
                        OnDuty = clientSiteActivity.OnDuty,
                        OffDuty = clientSiteActivity.OffDuty,
                        ActivityDescription = clientSiteActivity.ActivityDescription != string.Empty ? clientSiteActivity.ActivityDescription : "Edited"
                    });

                }


                _context.SaveChanges();
            }
            catch (Exception ex)
            {

            }
        }

        public void SaveRadioChecklistEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity)
        {
            try
            {
                if (clientSiteActivity.Id == 0)
                {

                    _context.ClientSiteRadioChecksActivityStatus.Add(new ClientSiteRadioChecksActivityStatus()
                    {
                        ClientSiteId = clientSiteActivity.ClientSiteId,
                        GuardId = clientSiteActivity.GuardId,
                        LastIRCreatedTime = clientSiteActivity.LastIRCreatedTime,
                        LastKVCreatedTime = clientSiteActivity.LastKVCreatedTime,
                        LastLBCreatedTime = clientSiteActivity.LastLBCreatedTime,
                        GuardLoginTime = clientSiteActivity.GuardLoginTime,
                        GuardLogoutTime = clientSiteActivity.GuardLogoutTime,
                        IRId = clientSiteActivity.IRId,
                        KVId = clientSiteActivity.KVId,
                        LBId = clientSiteActivity.LBId,
                        ActivityType = clientSiteActivity.ActivityType,
                        ActivityDescription = clientSiteActivity.ActivityDescription,
                        OnDuty = clientSiteActivity.OnDuty,
                        OffDuty = clientSiteActivity.OffDuty,
                        GuardLoginTimeLocal = clientSiteActivity.GuardLoginTimeLocal,
                        GuardLoginTimeLocalWithOffset = clientSiteActivity.GuardLoginTimeLocalWithOffset,
                        GuardLoginTimeZone = clientSiteActivity.GuardLoginTimeZone,
                        GuardLoginTimeZoneShort = clientSiteActivity.GuardLoginTimeZoneShort,
                        GuardLoginTimeUtcOffsetMinute = clientSiteActivity.GuardLoginTimeUtcOffsetMinute
                    });

                }
                else
                {

                    var clientSiteActivityToUpdate = _context.ClientSiteRadioChecksActivityStatus.SingleOrDefault(x => x.Id == clientSiteActivity.Id);
                    if (clientSiteActivityToUpdate == null)
                        throw new InvalidOperationException();

                    clientSiteActivityToUpdate.ClientSiteId = clientSiteActivity.ClientSiteId;
                    clientSiteActivityToUpdate.GuardId = clientSiteActivity.GuardId;
                    clientSiteActivityToUpdate.LastIRCreatedTime = clientSiteActivity.LastIRCreatedTime;
                    clientSiteActivityToUpdate.LastKVCreatedTime = clientSiteActivity.LastKVCreatedTime;
                    clientSiteActivityToUpdate.LastLBCreatedTime = clientSiteActivity.LastLBCreatedTime;
                    clientSiteActivityToUpdate.GuardLoginTime = clientSiteActivity.GuardLoginTime;
                    clientSiteActivityToUpdate.GuardLogoutTime = clientSiteActivity.GuardLogoutTime;
                    clientSiteActivityToUpdate.IRId = clientSiteActivity.IRId;
                    clientSiteActivityToUpdate.KVId = clientSiteActivity.KVId;
                    clientSiteActivityToUpdate.LBId = clientSiteActivity.LBId;
                    clientSiteActivityToUpdate.ActivityType = clientSiteActivity.ActivityType;
                    clientSiteActivityToUpdate.ActivityDescription = clientSiteActivity.ActivityDescription;
                }

                _context.SaveChanges();
            }
            catch (Exception ex)
            {

            }
        }

        public List<ClientSiteRadioChecksActivityStatus> GetClientSiteRadioChecksActivityDetails()
        {
            return _context.ClientSiteRadioChecksActivityStatus.ToList();
        }
        private Dictionary<int, string> GetGuardMobiles(IEnumerable<int> guardIds)
        {
            var ids = guardIds.Distinct().ToList();
            return _context.Guards
                .Where(x => ids.Contains(x.Id))
                .Select(x => new { x.Id, x.Mobile })
                .ToDictionary(x => x.Id, x => x.Mobile);
        }

        // Numbers are typed in different formats (+61 (0) 4.., +61 4.., 04..), so only the last 9 digits are compared.
        private static string FindGuardPhoneInSiteName(string siteName, string guardMobile)
        {
            const int comparedDigits = 9;
            var guardDigits = new string((guardMobile ?? string.Empty).Where(char.IsDigit).ToArray());
            if (guardDigits.Length < comparedDigits)
                return null;

            var guardNumber = guardDigits[^comparedDigits..];
            var isInSiteName = System.Text.RegularExpressions.Regex.Matches(siteName ?? string.Empty, @"\+?\(?[0-9][0-9\s()\-]*[0-9]")
                .Any(x => new string(x.Value.Where(char.IsDigit).ToArray()).EndsWith(guardNumber));
            return isInSiteName ? guardMobile : null;
        }

        public List<RadioCheckListGuardData> GetActiveGuardDetails()
        {
            //Old Code repplaced due to performance issue
            ////var allvalues = _context.RadioCheckListGuardData.FromSqlRaw($"EXEC sp_GetActiveGuardDetailsForRC").ToList();
            //List<ClientSiteSmartWand> allphoneNumbers = _context.ClientSiteSmartWands.ToList();
            //foreach (var item in allvalues)
            //{
            //    var phoneNumbers = allphoneNumbers
            //   .Where(x => x.ClientSiteId == item.ClientSiteId)
            //   .Select(x => x.PhoneNumber)
            //   .ToList();
            //    var phoneNumbersString = string.Join("&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp", phoneNumbers);
            //    if (phoneNumbers.Count != 0)
            //    {
            //        item.hasmartwand = 1;

            //    }

            //    item.SiteName = item.SiteName + "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp <i class=\"fa fa-mobile\" aria-hidden=\"true\"></i> " + string.Join(",&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp", _context.ClientSiteSmartWands.Where(x => x.ClientSiteId == item.ClientSiteId).Select(x => x.PhoneNumber).ToList()) + "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp<span class=\"icon-satellite-3 satellite-3-fontsize\" aria-hidden=\"true\" id=\"btnUpArrow\"></span> ";
            //    item.Address = " <a id=\"btnActiveGuardsMap\" href=\"https://www.google.com/maps?q=" + item.GPS + "\"target=\"_blank\"><i class=\"fa fa-map-marker\" aria-hidden=\"true\"></i> </a>" + item.Address + " <input type=\"hidden\" class=\"form-control\" value=\"" + item.GPS + "\" id=\"txtGPSActiveguards\" />";
            //}
            //return allvalues;

            int retryCount = 5; // Number of retry attempts
            List<RadioCheckListGuardData> allValues = new List<RadioCheckListGuardData>();

            try
            {
                for (int attempt = 1; attempt <= retryCount; attempt++)
                {
                    try
                    {
                        // Attempt to execute the stored procedure
                        allValues = _context.RadioCheckListGuardData
                            .FromSqlRaw("EXEC sp_GetActiveGuardDetailsForRC")
                            .AsEnumerable()
                            .ToList();

                        if (allValues.Any())
                        {
                            break; // Exit loop if data is retrieved successfully
                        }
                        else
                        {
                            Console.WriteLine($"Attempt {attempt}: No data returned. Retrying...");
                        }
                    }
                    catch (SqlException sqlEx)
                    {
                        Console.WriteLine($"Attempt {attempt}: Database error - {sqlEx.Message}");
                        if (attempt == retryCount) throw; // Rethrow if final attempt fails
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Attempt {attempt}: Unexpected error - {ex.Message}");
                        if (attempt == retryCount) throw; // Rethrow if final attempt fails
                    }
                }

                // If no data retrieved after retries, return an empty list
                if (!allValues.Any())
                {
                    Console.WriteLine("No data retrieved after retries. Returning an empty list.");
                    return new List<RadioCheckListGuardData>();
                }

                // Fetch ClientSiteSmartWands for processing
                var smartWandLookup = _context.ClientSiteSmartWands.Where(wand => !wand.IsDeleted).ToLookup(wand => wand.ClientSiteId);
                var guardMobiles = GetGuardMobiles(allValues.Select(x => x.GuardId));

                var wandTages = _context.ClientSiteSmartWandTags.Where(wand => !wand.IsDeleted).ToLookup(wand => wand.ClientSiteId);

                //var WeekOftoday = DateTime.Now.DayOfWeek;
                //var kpisettingsday = _context.ClientSiteDayKpiSettings.Where(x => x.WeekDay == WeekOftoday).ToLookup(cs => cs.ClientSiteKpiSetting.ClientSiteId);

                var weekOfToday = DateTime.Now.DayOfWeek;
                var kpisettingsday = _context.ClientSiteDayKpiSettings
                    .Include(x => x.ClientSiteKpiSetting)
                    .Where(x => x.WeekDay == weekOfToday)
                    .Select(x => new
                    {
                        x,
                        x.ClientSiteKpiSetting.ClientSiteId
                    })
                    .AsNoTracking()
                    .AsEnumerable()
                    .ToLookup(x => x.ClientSiteId, x => x.x);

                foreach (var item in allValues)
                {
                    try
                    {
                        if (item == null) continue;

                        var phoneNumbers = smartWandLookup[item.ClientSiteId]
                            .Select(wand => wand.PhoneNumber)
                            .ToList();

                        var wandTagsForSite = wandTages[item.ClientSiteId];

                        if (phoneNumbers.Any() || wandTagsForSite.Any())
                        {
                            item.hasmartwand = 1;
                        }
                        if (wandTagsForSite.Any())
                        {
                            item.haswandtags = wandTagsForSite.Any() ? 1 : 0;
                        }

                        var PatrolFqForSite = kpisettingsday[item.ClientSiteId].FirstOrDefault();
                        item.PatrolFqForDayOrHour = PatrolFqForSite?.NoOfPatrols != null ? $"{PatrolFqForSite.NoOfPatrols} P{(PatrolFqForSite.PatrolFrequency == 1 ? "D" : "H")}&nbsp;&nbsp;&nbsp;&nbsp | &nbsp;&nbsp;&nbsp;&nbsp" : $"X XX&nbsp;&nbsp;&nbsp;&nbsp | &nbsp;&nbsp;&nbsp;&nbsp";

                        var phoneNumbersString = string.Join(",&nbsp;&nbsp;&nbsp;&nbsp", phoneNumbers);
                        item.SiteName =
                            $"{item.SiteName}" +
                            $"<span class=\"ml-2 align-middle text-nowrap text-truncate d-inline-block small\" style=\"max-width:900px;\">" +
                            $"<i class=\"fa fa-mobile align-middle\"></i> {phoneNumbersString}</span>" +
                            $"<span class=\"ml-2 align-middle icon-satellite-3 satellite-3-fontsize\" id=\"btnUpArrow\"></span>";
                        item.GuardPhoneInSiteName = FindGuardPhoneInSiteName(item.SiteName, guardMobiles.GetValueOrDefault(item.GuardId));

                        item.Address = $"<a id=\"btnActiveGuardsMap\" href=\"https://www.google.com/maps?q={item.GPS}\" target=\"_blank\">" +
                                       $"<i class=\"fa fa-map-marker\" aria-hidden=\"true\"></i></a> {item.Address}" +
                                       $"<input type=\"hidden\" class=\"form-control\" value=\"{item.GPS}\" id=\"txtGPSActiveguards\" />";
                    }
                    catch (Exception itemEx)
                    {
                        Console.WriteLine($"Error processing item with ClientSiteId: {item?.ClientSiteId}, Error: {itemEx.Message}");
                        continue;
                    }
                }

                return allValues;
            }
            catch (Exception finalEx)
            {
                Console.WriteLine($"Critical error after retries: {finalEx.Message}");
                return new List<RadioCheckListGuardData>(); // Return empty list on failure
            }
        }

        //public List<RadioCheckListInActiveGuardData> GetInActiveGuardDetails()
        //{

        //    var allvalues = _context.RadioCheckListInActiveGuardData.FromSqlRaw($"EXEC sp_GetInActiveGuardDetailsForRC").ToList();
        //    List<ClientSiteSmartWand> allphoneNumbers = _context.ClientSiteSmartWands.ToList();
        //    foreach (var item in allvalues)
        //    {
        //        var phoneNumbers = allphoneNumbers
        //        .Where(x => x.ClientSiteId == item.ClientSiteId)
        //        .Select(x => x.PhoneNumber)
        //        .ToList();
        //        var phoneNumbersString = string.Join("&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp", phoneNumbers);

        //        item.SiteName = item.SiteName + "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp <i class=\"fa fa-mobile\" aria-hidden=\"true\"></i> " + phoneNumbersString + "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp<span class=\"icon-satellite-3 satellite-3-fontsize\" aria-hidden=\"true\" id=\"btnUpArrow\"></span>";



        //        item.Address = " <a id=\"btnActiveGuardsMap\" href=\"https://www.google.com/maps?q=" + item.GPS + "\"target=\"_blank\"><i class=\"fa fa-map-marker\" aria-hidden=\"true\"></i> </a>" + item.Address + " <input type=\"hidden\" class=\"form-control\" value=\"" + item.GPS + "\" id=\"txtGPSActiveguards\" />";
        //    }
        //    return allvalues;
        //}


        public List<RadioCheckListInActiveGuardData> GetInActiveGuardDetails()
        {
            int retryCount = 5; // Number of retry attempts
            List<RadioCheckListInActiveGuardData> allValues = new List<RadioCheckListInActiveGuardData>();

            try
            {
                for (int attempt = 1; attempt <= retryCount; attempt++)
                {
                    try
                    {
                        // Attempt to execute the stored procedure
                        allValues = _context.RadioCheckListInActiveGuardData
                            .FromSqlRaw("EXEC sp_GetInActiveGuardDetailsForRC")
                            .AsEnumerable()
                            .ToList();

                        if (allValues.Any())
                        {
                            break; // Exit loop if data is retrieved successfully
                        }
                        else
                        {
                            Console.WriteLine($"Attempt {attempt}: No data returned. Retrying...");
                        }
                    }
                    catch (SqlException sqlEx)
                    {
                        Console.WriteLine($"Attempt {attempt}: Database error - {sqlEx.Message}");
                        if (attempt == retryCount) throw; // Rethrow if final attempt fails
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Attempt {attempt}: Unexpected error - {ex.Message}");
                        if (attempt == retryCount) throw; // Rethrow if final attempt fails
                    }
                }

                // If no data retrieved after retries, return an empty list
                if (!allValues.Any())
                {
                    Console.WriteLine("No data retrieved after retries. Returning an empty list.");
                    return new List<RadioCheckListInActiveGuardData>();
                }

                // Fetch ClientSiteSmartWands for processing
                var smartWandLookup = _context.ClientSiteSmartWands
                .Where(wand => !wand.IsDeleted)
                .ToLookup(wand => wand.ClientSiteId);
                var guardMobiles = GetGuardMobiles(allValues.Select(x => x.GuardId));

                foreach (var item in allValues)
                {
                    try
                    {
                        if (item == null) continue;

                        // Get phone numbers associated with the current site
                        var phoneNumbers = smartWandLookup[item.ClientSiteId]
                            .Select(wand => wand.PhoneNumber)
                            .ToList();


                        // Format phone numbers and site name
                        var phoneNumbersString = string.Join(",&nbsp;&nbsp;&nbsp;&nbsp", phoneNumbers);

                        item.SiteName =
                           $"{item.SiteName}" +
                           $"<span class=\"ml-2 align-middle text-nowrap text-truncate d-inline-block small\" style=\"max-width:900px;\">" +
                           $"<i class=\"fa fa-mobile align-middle\"></i> {phoneNumbersString}</span>" +
                           $"<span class=\"ml-2 align-middle icon-satellite-3 satellite-3-fontsize\" id=\"btnUpArrow\"></span>";
                        item.GuardPhoneInSiteName = FindGuardPhoneInSiteName(item.SiteName, guardMobiles.GetValueOrDefault(item.GuardId));

                        //item.SiteName = $"{item.SiteName}&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;" +
                        //                $"<i class=\"fa fa-mobile\" aria-hidden=\"true\"></i> {phoneNumbersString}" +
                        //                $"&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<span class=\"icon-satellite-3 satellite-3-fontsize\" aria-hidden=\"true\" id=\"btnUpArrow\"></span>";

                        // Format address with map link
                        item.Address = $"<a id=\"btnActiveGuardsMap\" href=\"https://www.google.com/maps?q={item.GPS}\" target=\"_blank\">" +
                                       $"<i class=\"fa fa-map-marker\" aria-hidden=\"true\"></i></a> {item.Address}" +
                                       $"<input type=\"hidden\" class=\"form-control\" value=\"{item.GPS}\" id=\"txtGPSActiveguards\" />";
                    }
                    catch (Exception itemEx)
                    {
                        Console.WriteLine($"Error processing item with ClientSiteId: {item?.ClientSiteId}, Error: {itemEx.Message}");
                        continue; // Continue processing other items even if one fails
                    }
                }

                return allValues;
            }
            catch (Exception finalEx)
            {
                Console.WriteLine($"Critical error after retries: {finalEx.Message}");
                return new List<RadioCheckListInActiveGuardData>(); // Return empty list on failure
            }
        }


        //logBookId delete for radio checklist-start
        public void DeleteClientSiteRadioCheckActivityStatusForLogBookEntry(int id)
        {
            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.LBId == id);
            if (clientSiteRadioCheckActivityStatusToDelete == null)
                throw new InvalidOperationException();
            foreach (var item in clientSiteRadioCheckActivityStatusToDelete)
            {
                _context.Remove(item);
            }


            _context.SaveChanges();


            var clientSiteRadioCheckActivityStatusToDelete_History = _context.ClientSiteRadioChecksActivityStatus_History.Where(x => x.LBId == id);
            if (clientSiteRadioCheckActivityStatusToDelete_History == null)
                throw new InvalidOperationException();
            foreach (var item in clientSiteRadioCheckActivityStatusToDelete_History)
            {
                _context.Remove(item);
            }


            _context.SaveChanges();
        }
        public void SignOffClientSiteRadioCheckActivityStatusForLogBookEntry(int GuardId, int ClientSiteId)
        {
            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardId == GuardId && x.ClientSiteId == ClientSiteId);
            if (clientSiteRadioCheckActivityStatusToDelete == null)
                throw new InvalidOperationException();
            foreach (var item in clientSiteRadioCheckActivityStatusToDelete)
            {
                _context.Remove(item);
            }



            _context.SaveChanges();

        }
        /* Find all the Activity of the user */
        public bool getIfAnyActivityInbufferTime(int GuardId, int ClientSiteId)
        {
            bool status = false;
            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardId == GuardId && x.ClientSiteId == ClientSiteId && x.GuardLoginTime == null).ToList();

            if (clientSiteRadioCheckActivityStatusToDelete.Count > 0)
            {
                foreach (var activity in clientSiteRadioCheckActivityStatusToDelete)
                {
                    if (activity.LastIRCreatedTime != null)
                    {
                        if ((DateTime.Now - activity.LastIRCreatedTime).Value.TotalMinutes < 90)
                        {
                            status = true;
                            break;
                        }
                    }
                    if (activity.LastKVCreatedTime != null)
                    {
                        if ((DateTime.Now - activity.LastKVCreatedTime).Value.TotalMinutes < 90)
                        {
                            status = true;
                            break;
                        }
                    }
                    if (activity.LastLBCreatedTime != null)
                    {
                        if ((DateTime.Now - activity.LastLBCreatedTime).Value.TotalMinutes < 90)
                        {
                            status = true;
                            break;
                        }
                    }
                    if (activity.LastSWCreatedTime != null)
                    {
                        if ((DateTime.Now - activity.LastSWCreatedTime).Value.TotalMinutes < 90)
                        {
                            status = true;
                            break;
                        }
                    }
                }
            }
            else
            {
                return status = false;
            }

            return status;

        }
        //logBookId delete for radio checklist-end

        public void DeleteClientSiteRadioChecksActivity(ClientSiteRadioChecksActivityStatus ClientSiteRadioChecksActivityStatus)
        {
            var ClientSiteRadioChecksActivity = _context.ClientSiteRadioChecksActivityStatus.SingleOrDefault(x => x.Id == ClientSiteRadioChecksActivityStatus.Id);
            if (ClientSiteRadioChecksActivity != null)
            {
                /*var clientSiteRcStatus = _context.ClientSiteRadioChecks.Where(x => x.GuardId == ClientSiteRadioChecksActivity.GuardId && x.ClientSiteId == ClientSiteRadioChecksActivity.ClientSiteId);
                /* remove the Pervious Status*/
                /*if (clientSiteRcStatus != null)
                  /*  _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);*/

                _context.ClientSiteRadioChecksActivityStatus.Remove(ClientSiteRadioChecksActivity);

            }
            _context.SaveChanges();

        }

        //for getting logbookdetails of the guard-start
        public List<RadioCheckListGuardLoginData> GetActiveGuardlogBookDetails(int clientSiteId, int guardId)
        {
            var param1 = new SqlParameter();
            param1.ParameterName = "@ClientSiteId";
            param1.SqlDbType = SqlDbType.Int;
            param1.SqlValue = clientSiteId;

            var param2 = new SqlParameter();
            param2.ParameterName = "@GuardId";
            param2.SqlDbType = SqlDbType.Int;
            param2.SqlValue = guardId;


            var allvalues = _context.RadioCheckListGuardLoginData.FromSqlRaw($"EXEC sp_GetActiveGuardLogBookDetailsForRC @ClientSiteId,@GuardId", param1, param2).ToList();

            return allvalues;
        }
        //for getting logbookdetails of the guard-end

        //for getting logbook history of the guard-start
        public List<GuardLog> GetActiveGuardlogBookHistory(int clientSiteId, int guardId)
        {
            List<GuardLog> gl = new List<GuardLog>();
            if (clientSiteId == 0 || guardId == 0)
            {
                return gl;
            }
            var logins = _context.GuardLogins.Where(x => x.GuardId == guardId) // && x.ClientSiteId == clientSiteId
                .Include(y => y.ClientSiteLogBook).Where(t => t.ClientSiteLogBook.Type == LogBookType.DailyGuardLog)
                .OrderByDescending(d => d.LoginDate)
                .Take(1).FirstOrDefault();
            if (logins == null)
            {
                return gl;
            }

            var guardhistory = _context.GuardLogs.Where(x => x.GuardLoginId == logins.Id && x.ClientSiteLogBookId == logins.ClientSiteLogBookId)
                .OrderByDescending(x => x.EventDateTime)
                .Take(1).ToList();

            return guardhistory;
        }
        //for getting logbook history of the guard-end

        //for getting Incident Report history of the guard-start
        public List<IncidentReport> GetActiveGuardIncidentReportHistory(int clientSiteId, int guardId)
        {
            List<IncidentReport> irl = new List<IncidentReport>();
            if (clientSiteId == 0 || guardId == 0)
            {
                return irl;
            }

            var irh = _context.IncidentReports.Where(x => x.GuardId == guardId) // && x.ClientSiteId == clientSiteId
                .OrderByDescending(x => x.CreatedOn)
                .Take(1).ToList();
            return irh;
        }
        //for getting Incident Report history of the guard-end

        //for getting Key Vehicle history of the guard-start
        public List<KeyVehicleLog> GetActiveGuardKeyVehicleHistory(int clientSiteId, int guardId)
        {
            List<KeyVehicleLog> gl = new List<KeyVehicleLog>();
            if (clientSiteId == 0 || guardId == 0)
            {
                return gl;
            }
            var logins = _context.GuardLogins.Where(x => x.GuardId == guardId) // && x.ClientSiteId == clientSiteId
                .Include(y => y.ClientSiteLogBook).Where(t => t.ClientSiteLogBook.Type == LogBookType.VehicleAndKeyLog)
                .OrderByDescending(d => d.LoginDate)
                .Take(1).FirstOrDefault();
            if (logins == null)
            {
                return gl;
            }
            try
            {
                var guardhistory = _context.KeyVehicleLogs.Where(x => x.GuardLoginId == logins.Id && x.ClientSiteLogBookId == logins.ClientSiteLogBookId
                && x.EntryCreatedDateTimeLocal != null)
                .OrderByDescending(x => x.EntryCreatedDateTimeLocal)
                .Take(1).ToList();

                if (guardhistory.Count > 0)
                {
                    gl = guardhistory;
                    gl.ForEach(x =>
                    {
                        x.IndividualTitle = "KV Log";
                        x.RubbishDeduction = true;
                    });
                }
                else
                {
                    var guardloghistory = _context.GuardLogs.Where(x => x.GuardLoginId == logins.Id && x.ClientSiteLogBookId == logins.ClientSiteLogBookId)
                        .OrderByDescending(x => x.EventDateTime)
                        .Take(1).ToList();
                    if (guardloghistory.Count > 0)
                    {
                        KeyVehicleLog glh = new KeyVehicleLog();
                        glh.Id = guardloghistory.First().Id;
                        glh.IndividualTitle = guardloghistory.First().Notes;
                        glh.RubbishDeduction = false;
                        glh.EntryCreatedDateTimeLocal = guardloghistory.First().EventDateTimeLocal;
                        glh.EntryCreatedDateTimeZoneShort = guardloghistory.First().EventDateTimeZoneShort;
                        gl.Add(glh);
                    }

                }

            }
            catch (Exception)
            {
                // throw;
            }


            return gl;
        }
        //for getting Key Vehicle history of the guard-end


        //for getting SmartWand history of the guard-start
        public List<SmartWandScanGuardHistory> GetActiveGuardSwHistory(int clientSiteId, int guardId)
        {
            List<SmartWandScanGuardHistory> swl = new List<SmartWandScanGuardHistory>();
            if (clientSiteId == 0 || guardId == 0)
            {
                return swl;
            }

            var swh = _context.SmartWandScanGuardHistory.Where(x => x.GuardId == guardId) // && x.ClientSiteId == clientSiteId
                .OrderByDescending(x => x.InspectionStartDatetimeLocal)
                .Take(1).ToList();
            return swh;
        }
        //for getting SmartWand history of the guard-end

        //for getting the details of guards not available-start
        public List<RadioCheckListNotAvailableGuardData> GetNotAvailableGuardDetails()
        {

            var allvalues = _context.RadioCheckListNotAvailableGuardData.FromSqlRaw($"EXEC sp_GetNotAvailableGuardDetailsForRC").ToList();
            foreach (var item in allvalues)
            {
                var phoneNumbers = _context.ClientSiteSmartWands
               .Where(x => x.ClientSiteId == item.ClientSiteId)
               .Select(x => x.PhoneNumber)
               .ToList();
                var phoneNumbersString = string.Join("&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp", phoneNumbers);

                item.SiteName = item.SiteName + "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp <i class=\"fa fa-mobile\" aria-hidden=\"true\"></i> " + string.Join(",&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp", _context.ClientSiteSmartWands.Where(x => x.ClientSiteId == item.ClientSiteId).Select(x => x.PhoneNumber).ToList()) + " <i class=\"fa fa-caret-down\" aria-hidden=\"true\" id=\"btnUpArrow\"></i> ";
                item.Address = " <a id=\"btnActiveGuardsMap\" href=\"https://www.google.com/maps?q=" + item.GPS + "\"target=\"_blank\"><i class=\"fa fa-map-marker\" aria-hidden=\"true\"></i> </a>" + item.Address + " <input type=\"hidden\" class=\"form-control\" value=\"" + item.GPS + "\" id=\"txtGPSActiveguards\" />";
            }
            return allvalues;
        }
        //for getting the details of guards not available-end//for getting key vehicle log details of the  guard-start

        public List<RadioCheckListGuardKeyVehicleData> GetActiveGuardKeyVehicleLogDetails(int clientSiteId, int guardId)
        {
            var param1 = new SqlParameter();
            param1.ParameterName = "@ClientSiteId";
            param1.SqlDbType = SqlDbType.Int;
            param1.SqlValue = clientSiteId;

            var param2 = new SqlParameter();
            param2.ParameterName = "@GuardId";
            param2.SqlDbType = SqlDbType.Int;
            param2.SqlValue = guardId;


            var allvalues = _context.RadioCheckListGuardKeyVehicleData.FromSqlRaw($"EXEC sp_GetActiveGuardKeyVehicleDetailsForRC @ClientSiteId,@GuardId", param1, param2).ToList();

            return allvalues;
        }
        //for getting  key vehicle log details of the  guard-end

        //for getting incident report details of the  guard-start

        public List<RadioCheckListGuardIncidentReportData> GetActiveGuardIncidentReportDetails(int clientSiteId, int guardId)
        {
            var param1 = new SqlParameter();
            param1.ParameterName = "@ClientSiteId";
            param1.SqlDbType = SqlDbType.Int;
            param1.SqlValue = clientSiteId;

            var param2 = new SqlParameter();
            param2.ParameterName = "@GuardId";
            param2.SqlDbType = SqlDbType.Int;
            param2.SqlValue = guardId;


            var allvalues = _context.RadioCheckListGuardIncidentReportData.FromSqlRaw($"EXEC sp_GetActiveGuardIncidentReportsDetailsForRC @ClientSiteId,@GuardId", param1, param2).ToList();

            return allvalues;
        }
        //for getting  incident report details of the  guard-end

        //for getting SW details of the  guard-start

        public List<RadioCheckListSWReadData> GetActiveGuardSWDetails(int clientSiteId, int guardId)
        {
            var param1 = new SqlParameter();
            param1.ParameterName = "@ClientSiteId";
            param1.SqlDbType = SqlDbType.Int;
            param1.SqlValue = clientSiteId;

            var param2 = new SqlParameter();
            param2.ParameterName = "@GuardId";
            param2.SqlDbType = SqlDbType.Int;
            param2.SqlValue = guardId;


            var allvalues = _context.RadioCheckListSWReadData.FromSqlRaw($"EXEC sp_GetActiveGuardSWDetailsForRC @ClientSiteId,@GuardId", param1, param2).ToList();

            return allvalues;
        }
        //for getting  SW details of the  guard-end
        public Guard GetGuards(int guardId)
        {

            return _context.Guards.Where(x => x.Id == guardId).FirstOrDefault();
        }

        public KeyVehicleLog GetCompanyDetailsVehLog(string companyName)
        {
            if (companyName == null)
            {
                // Handle the case where companyName is null
                return null;
            }

            return _context.KeyVehicleLogs.FirstOrDefault(x => x.CompanyName == companyName);

        }
        public void DeleteClientSiteRadioCheckActivityStatusForKeyVehicleEntry(int id)
        {
            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.KVId == id);
            if (clientSiteRadioCheckActivityStatusToDelete == null)
                throw new InvalidOperationException();
            foreach (var item in clientSiteRadioCheckActivityStatusToDelete)
            {
                _context.Remove(item);
            }

            _context.SaveChanges();


            var clientSiteRadioCheckActivityStatusToDelete_History = _context.ClientSiteRadioChecksActivityStatus_History.Where(x => x.KVId == id);
            if (clientSiteRadioCheckActivityStatusToDelete_History == null)
                throw new InvalidOperationException();
            foreach (var item in clientSiteRadioCheckActivityStatusToDelete_History)
            {
                _context.Remove(item);
            }


            _context.SaveChanges();
        }
        public int GetClientSiteLogBookId(int clientsiteId, LogBookType type, DateTime date)
        {
            return _context.ClientSiteLogBooks
                 .SingleOrDefault(z => z.ClientSiteId == clientsiteId && z.Type == type && z.Date == date).Id;
        }

        // p6#73 timezone bug - Added by binoy 24-01-2024
        public int GetClientSiteLogBookIdByLogBookMaxID(int clientSiteId, LogBookType type, out DateTime logbookDate)
        {
            // Pick today’s date (or replace with your timezone helper)
            var todayDate = DateTime.Today;

            // Try to get an existing logbook for this site & type on today’s date
            var logBook = _context.ClientSiteLogBooks
                .Where(z => z.ClientSiteId == clientSiteId && z.Type == type && z.Date == todayDate)
                .OrderByDescending(z => z.Id)
                .FirstOrDefault();

            if (logBook != null)
            {
                logbookDate = logBook.Date;
                return logBook.Id;
            }
            else
            {
                // No logbook found, so create one
                var newLogBook = new ClientSiteLogBook
                {
                    ClientSiteId = clientSiteId,
                    Type = type,
                    Date = todayDate
                };

                _context.ClientSiteLogBooks.Add(newLogBook);
                _context.SaveChanges();

                logbookDate = newLogBook.Date;
                return newLogBook.Id;
            }
        }


        public void SaveClientSiteRadioCheck(ClientSiteRadioCheck clientSiteRadioCheck)
        {

            try
            {

                var clientSiteRcStatus = _context.ClientSiteRadioChecks.Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId);
                /* remove the Pervious Status*/
                if (clientSiteRcStatus != null)
                {
                    _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);


                    if (clientSiteRadioCheck.Status == "Off Duty (RC automatic logoff)")
                    {
                        /* Check if Manning type notfication */
                        var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                        if (checkIfTypeOneManning.Count == 0)
                        {

                            // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- Start -- added by Binoy - 02-02-2024
                            // To Log the entry to the last logbook id of the client.
                            var logbookdate = DateTime.Today;
                            var logbooktype = LogBookType.DailyGuardLog;
                            var logBookId = GetClientSiteLogBookIdByLogBookMaxID(clientSiteRadioCheck.ClientSiteId, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                            var logbook = _context.ClientSiteLogBooks.SingleOrDefault(z => z.Id == logBookId);

                            // Site's own time and GMT label, not the server's
                            var siteTime = new GuardLog();
                            SiteTimeZoneHelper.SetSiteLocalTime(siteTime, GetSiteTimezoneString(clientSiteRadioCheck.ClientSiteId), DateTime.UtcNow);
                            var tznm = siteTime.EventDateTimeZone;
                            var tzshrtnm = siteTime.EventDateTimeZoneShort;
                            var tzoffmin = siteTime.EventDateTimeUtcOffsetMinute;
                            var tztm = siteTime.EventDateTimeLocal;
                            var tztmwithoffset = siteTime.EventDateTimeLocalWithOffset;

                            // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- End -- added by Binoy - 02-02-2024


                            //   var logbook = _context.ClientSiteLogBooks
                            //.SingleOrDefault(z => z.ClientSiteId == clientSiteRadioCheck.ClientSiteId && z.Type == LogBookType.DailyGuardLog && z.Date == DateTime.Today);

                            //   int logBookId;
                            //   if (logbook == null)
                            //   {
                            //       var newLogBook = new ClientSiteLogBook()
                            //       {
                            //           ClientSiteId = clientSiteRadioCheck.ClientSiteId,
                            //           Type = LogBookType.DailyGuardLog,
                            //           Date = DateTime.Today
                            //       };

                            //       if (newLogBook.Id == 0)
                            //       {
                            //           _context.ClientSiteLogBooks.Add(newLogBook);
                            //       }
                            //       else
                            //       {
                            //           var logBookToUpdate = _context.ClientSiteLogBooks.SingleOrDefault(z => z.Id == newLogBook.Id);
                            //           if (logBookToUpdate != null)
                            //           {
                            //               // nothing to update
                            //           }
                            //       }
                            //       _context.SaveChanges();
                            //       logBookId = newLogBook.Id;

                            //   }
                            //   else
                            //   {
                            //       logBookId = logbook.Id;
                            //   } 



                            // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- added by Binoy - 04-02-2024
                            // z.OnDuty.Date == DateTime.Today changed to z.OnDuty.Date == logbookdate.Date

                            //  var guardLoginId = _context.GuardLogins
                            // .SingleOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);

                            var guardLoginId = _context.GuardLogins
                            .SingleOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == logbookdate.Date);
                            if (guardLoginId != null)
                            {
                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    GuardLoginId = guardLoginId.Id,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Off Duty (RC automatic logoff)",
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tztm, // Task p6#73_TimeZone issue -- added by Binoy - Start
                                    EventDateTimeLocalWithOffset = tztmwithoffset,
                                    EventDateTimeZone = tznm,
                                    EventDateTimeZoneShort = tzshrtnm,
                                    EventDateTimeUtcOffsetMinute = tzoffmin // Task p6#73_TimeZone issue -- added by Binoy - End

                                };
                                SaveGuardLog(guardLog);
                                var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                if (guardLoginToUpdate != null)
                                {
                                    guardLoginToUpdate.OffDuty = DateTime.Now;
                                    _context.SaveChanges();
                                }

                            }
                            else
                            {
                                var latestRecord = _context.GuardLogins
                                .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                .OrderByDescending(r => r.Id)
                                 .FirstOrDefault();
                                if (latestRecord != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = latestRecord.Id,
                                        EventDateTime = DateTime.Now,
                                        Notes = "Off Duty (RC automatic logoff)",
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tztm, // Task p6#73_TimeZone issue -- added by Binoy - Start
                                        EventDateTimeLocalWithOffset = tztmwithoffset,
                                        EventDateTimeZone = tznm,
                                        EventDateTimeZoneShort = tzshrtnm,
                                        EventDateTimeUtcOffsetMinute = tzoffmin // Task p6#73_TimeZone issue -- added by Binoy - End

                                    };
                                    SaveGuardLog(guardLog);
                                    var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                    if (guardLoginToUpdate != null)
                                    {
                                        guardLoginToUpdate.OffDuty = DateTime.Now;
                                        _context.SaveChanges();
                                    }

                                }

                            }


                            //var signOffEntry = new GuardLog()
                            //{
                            //    ClientSiteLogBookId = clientSiteLogBookId,
                            //    GuardLoginId = guardLoginId,
                            //    EventDateTime = DateTime.Now,
                            //    Notes = "Guard Off Duty (Logbook Signout)",
                            //    IsSystemEntry = true
                            //};
                            //_guardLogDataProvider.SaveGuardLog(signOffEntry);
                            //_guardDataProvider.UpdateGuardOffDuty(guardLoginId, DateTime.Now);


                            var ClientSiteRadioChecksActivityDetails = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null);
                            foreach (var ClientSiteRadioChecksActivity in ClientSiteRadioChecksActivityDetails)
                            {
                                ClientSiteRadioChecksActivity.GuardLogoutTime = DateTime.Now;
                                UpdateRadioChecklistLogOffEntry(ClientSiteRadioChecksActivity);

                                var newstatu = new ClientSiteRadioCheck()
                                {
                                    ClientSiteId = ClientSiteRadioChecksActivity.ClientSiteId,
                                    GuardId = ClientSiteRadioChecksActivity.GuardId,
                                    Status = "Off Duty (RC automatic logoff)",
                                    CheckedAt = DateTime.Now,
                                    Active = true,
                                    RadioCheckStatusId = 1,
                                };
                                _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                                _context.ClientSiteRadioChecks.Add(newstatu);
                                _context.SaveChanges();
                                /* Update Radio check status logOff*/

                            }

                        }
                        else
                        {
                            _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                            _context.SaveChanges();

                            /* Remove the Notification Row */
                            var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                            _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                            _context.SaveChanges();
                        }

                    }
                    else
                    {
                        _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                        _context.SaveChanges();


                    }
                }
            }
            catch (Exception ex)
            {


            }
        }





        public void SaveClientSiteRadioCheckStatusFromlogBook(ClientSiteRadioCheck clientSiteRadioCheck)
        {
            var clientSiteRcStatus = _context.ClientSiteRadioChecks.Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId);
            /* remove the Pervious Status*/
            if (clientSiteRcStatus != null)
            {
                var ClientSiteRadioChecksActivityDetails = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null);
                foreach (var ClientSiteRadioChecksActivity in ClientSiteRadioChecksActivityDetails)
                {
                    ClientSiteRadioChecksActivity.GuardLogoutTime = DateTime.Now;
                    UpdateRadioChecklistLogOffEntry(ClientSiteRadioChecksActivity);

                    var newstatu = new ClientSiteRadioCheck()
                    {
                        ClientSiteId = ClientSiteRadioChecksActivity.ClientSiteId,
                        GuardId = ClientSiteRadioChecksActivity.GuardId,
                        Status = "Off Duty",
                        RadioCheckStatusId = 1,
                        CheckedAt = DateTime.Now,
                        Active = true
                    };
                    _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                    _context.ClientSiteRadioChecks.Add(newstatu);
                    _context.SaveChanges();
                    /* Update Radio check status logOff*/


                }
            }
        }


        public void SaveClientSiteRadioCheckStatusFromlogBookNewUpdate(ClientSiteRadioCheck clientSiteRadioCheck)
        {
            var clientSiteRcStatus = _context.ClientSiteRadioChecks.Where(x => x.GuardId == clientSiteRadioCheck.GuardId &&
            x.ClientSiteId == clientSiteRadioCheck.ClientSiteId).ToList();
            /* remove the Pervious Status*/
            if (clientSiteRcStatus.Count != 0)
            {
                if (clientSiteRcStatus != null)
                {
                    _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                    _context.SaveChanges();
                    _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                    _context.SaveChanges();
                    /* Update Radio check status logOff*/
                }
            }
            else
            {

                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                _context.SaveChanges();

            }
        }
        public int GetGuardLoginId(int clientsitelogbookId, int guardId, DateTime date)
        {
            // Use FirstOrDefault with ordering to prevent "Sequence contains more than one element" error
            // This ensures robustness if multiple login records exist for the same criteria.
            return _context.GuardLogins
                .OrderByDescending(z => z.Id)
                .FirstOrDefault(z => z.ClientSiteLogBookId == clientsitelogbookId && z.GuardId == guardId && z.OnDuty.Date == date.Date)?.Id ?? 0;
        }
        public List<GuardLog> GetGuardLogsId(int logBookId, DateTime logDate, int guardLoginId, IrEntryType type, string notes)
        {
            return _context.GuardLogs
               .Where(z => z.ClientSiteLogBookId == logBookId && z.EventDateTime >= logDate && z.EventDateTime < logDate.AddDays(1)
               && z.GuardLoginId == guardLoginId && z.IrEntryType == type && z.Notes == notes).ToList();


        }
        public void UpdateRadioChecklistEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity)
        {
            try
            {


                var clientSiteActivityToUpdate = _context.ClientSiteRadioChecksActivityStatus.SingleOrDefault(x => x.Id == clientSiteActivity.Id);
                if (clientSiteActivityToUpdate == null)
                    throw new InvalidOperationException();
                clientSiteActivityToUpdate.NotificationCreatedTime = clientSiteActivity.NotificationCreatedTime;




                _context.SaveChanges();
            }
            catch (Exception ex)
            {

            }
        }

        public void UpdateRadioChecklistLogOffEntry(ClientSiteRadioChecksActivityStatus clientSiteActivity)
        {
            try
            {


                var clientSiteActivityToUpdate = _context.ClientSiteRadioChecksActivityStatus.SingleOrDefault(x => x.Id == clientSiteActivity.Id);
                if (clientSiteActivityToUpdate == null)
                    throw new InvalidOperationException();
                clientSiteActivityToUpdate.GuardLogoutTime = clientSiteActivity.GuardLogoutTime;
                _context.SaveChanges();
            }
            catch (Exception ex)
            {

            }
        }
        public List<GuardLogin> GetGuardLogins(int guardLoginId)
        {
            return _context.GuardLogins.Where(z => z.Id == guardLoginId).ToList();
        }

        /// <summary>
        /// Fetches all states that have a public holiday defined for the given date.
        /// Added by Antigravity - 2026-05-06 - To fix state-specific PH demarcation.
        /// </summary>
        private List<string> GetStatesWithPublicHoliday(DateTime dateToCheck)
        {
            // Fetch holidays that are active on that date (including recurring ones)
            var holidaysToday = _context.BroadcastBannerCalendarEvents
                .Where(x => x.IsPublicHoliday && (x.RepeatYearly || (x.ExpiryDate.Date >= dateToCheck && x.StartDate.Date <= dateToCheck)))
                .ToList();

            var results = new List<string>();
            foreach (var h in holidaysToday)
            {
                // Verify the date match for recurring holidays
                bool dateMatches = (dateToCheck >= h.StartDate.Date && dateToCheck <= h.ExpiryDate.Date) ||
                                   (h.RepeatYearly && h.StartDate.Month == dateToCheck.Month && h.StartDate.Day == dateToCheck.Day);

                if (dateMatches)
                {
                    var states = _context.PublicHolidayStates
                        .Where(s => s.CalendarEventId == h.id && !s.IsDeleted)
                        .Select(s => s.State.Trim().ToUpper())
                        .ToList();

                    if (states.Count == 0)
                    {
                        // If no specific states are defined, it's considered a National (ALL) holiday.
                        results.Add("ALL");
                    }
                    else
                    {
                        results.AddRange(states);
                    }
                }
            }
            return results.Distinct().ToList();
        }

        /* The dates whose shifts can be running at a site right now: the server's date, plus the site's own
           date when it differs. From 23:00 in QLD (21:00 in WA) during daylight saving the server is already
           on the next day, so using only the server's date left the end of that day's shifts unchecked. */
        private static List<DateTime> GetShiftDates(string timezoneString)
        {
            var siteToday = SiteTimeZoneHelper.UtcToSiteLocal(DateTime.UtcNow, SiteTimeZoneHelper.Resolve(timezoneString)).Date;
            return new[] { DateTime.Today, siteToday }.Distinct().ToList();
        }

        /* Is there any logbook activity between two site-local times? For sites on the server's clock this is the
           original comparison. For the others, EventDateTime is server time on most entries and site time on some,
           so the stored moment with its offset is compared instead. */
        private bool HasLogbookEntryInWindow(int clientSiteId, DateTime shiftDate, DateTime windowStart, DateTime windowEnd, TimeZoneInfo siteTimeZone)
        {
            var today = DateTime.Today;
            var entries = _context.GuardLogs.Where(x => x.ClientSiteLogBook.ClientSiteId == clientSiteId
                && (x.ClientSiteLogBook.Date == today || x.ClientSiteLogBook.Date == shiftDate)
                && x.EventType != (int)GuardLogEventType.NoGuardLogin);

            var utcNow = DateTime.UtcNow;
            var serverAhead = TimeZoneInfo.Local.GetUtcOffset(utcNow) - siteTimeZone.GetUtcOffset(utcNow);
            if (serverAhead == TimeSpan.Zero)
                return entries.Any(x => x.EventDateTime >= windowStart && x.EventDateTime <= windowEnd);

            var start = new DateTimeOffset(windowStart, siteTimeZone.GetUtcOffset(windowStart));
            var end = new DateTimeOffset(windowEnd, siteTimeZone.GetUtcOffset(windowEnd));
            var serverStart = windowStart + serverAhead;
            var serverEnd = windowEnd + serverAhead;
            return entries.Any(x => x.EventDateTimeLocalWithOffset != null
                ? x.EventDateTimeLocalWithOffset >= start && x.EventDateTimeLocalWithOffset <= end
                : x.EventDateTime >= serverStart && x.EventDateTime <= serverEnd);
        }

        /* A roster time ("H:mm") on the given shift date */
        private static DateTime GetShiftTime(DateTime shiftDate, string time)
        {
            // Unspecified: it is site time, and DateTimeOffset rejects a "Local" (server) date with a site offset
            return DateTime.SpecifyKind(shiftDate.Date, DateTimeKind.Unspecified)
                .Add(DateTime.ParseExact(time, "H:mm", null, System.Globalization.DateTimeStyles.None).TimeOfDay);
        }

        /* New Change by dileep for P4 task 17 Start */
        public void GetGuardManningDetails(DayOfWeek currentDay)
        {
            try
            {
                /*remove all the manning notification Start for showing today's manning*/

                var notificationDetailsAll = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardLoginTime != null && x.NotificationType == 1);
                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(notificationDetailsAll);
                _context.SaveChanges();

                /* remove all the manning notification end */

                /* get the manning details corresponding to the currentDay*/
                /* type 2 for avoid petrol car*/
                /*IsPHO check if its a public holyday */
                /*ScheduleisActive activate for particular  Site*/

                // Fetch PH states today to skip normal manning for those states - Added 2026-05-06 to ensure state-specific PH timing is used instead
                var phStates = new Dictionary<DateTime, List<string>>();

                // The day before/after are loaded too: a site in another timezone can still be on that day (see GetShiftDates)
                var previousDay = (DayOfWeek)(((int)currentDay + 6) % 7);
                var nextDay = (DayOfWeek)(((int)currentDay + 1) % 7);
                var clientSiteManningKpiSettings = _context.ClientSiteManningKpiSettings.Include(x => x.ClientSiteKpiSetting).ThenInclude(x => x.ClientSite).
                    Where(x => (x.WeekDay == currentDay || x.WeekDay == previousDay || x.WeekDay == nextDay) && x.Type == "2" && x.IsPHO != 1 && x.ClientSiteKpiSetting.ScheduleisActive == true).ToList();
                foreach (var (manning, shiftDate) in clientSiteManningKpiSettings
                    .SelectMany(m => GetShiftDates(m.ClientSiteKpiSetting?.TimezoneString).Where(d => d.DayOfWeek == m.WeekDay).Select(d => (m, d))))
                {
                    // Skip normal manning if today is a public holiday for this site's state - Added 2026-05-06
                    if (!phStates.TryGetValue(shiftDate, out var phStatesToday))
                        phStates[shiftDate] = phStatesToday = GetStatesWithPublicHoliday(shiftDate);
                    var siteState = manning.ClientSiteKpiSetting?.ClientSite?.State?.Trim().ToUpper();
                    if (phStatesToday.Contains("ALL") || (!string.IsNullOrEmpty(siteState) && phStatesToday.Contains(siteState)))
                    {
                        continue;
                    }
                    try
                    {
                        if (manning.EmpHoursStart != null && manning.EmpHoursEnd != null)
                        {
                            /* Check the number of logins */
                            var numberOfLogin = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == null).Count() == 0;
                            if (numberOfLogin)
                            {    /* No login found */
                                /* find the emp Hours  Start time -5 (ie show notification 5 min before the guard login in the site) */
                                var dateTime = GetShiftTime(shiftDate, manning.EmpHoursStart).AddMinutes(-5);
                                var dateendTime = GetShiftTime(shiftDate, manning.EmpHoursEnd).AddMinutes(1);

                                // Get the current server time (UTC)
                                DateTime serverTimeUtc = DateTime.UtcNow;
                                // Find the site's time zone (for example, W. Australia Standard Time)
                                TimeZoneInfo siteTimeZone;

                                try
                                {
                                    string tzString = manning.ClientSiteKpiSetting?.TimezoneString;

                                    if (string.IsNullOrEmpty(tzString))
                                    {
                                        // Default to AUS Eastern Standard Time
                                        siteTimeZone = TimeZoneInfo.FindSystemTimeZoneById("AUS Eastern Standard Time");
                                    }
                                    else
                                    {
                                        siteTimeZone = TimeZoneInfo.FindSystemTimeZoneById(tzString);
                                    }
                                }
                                catch (TimeZoneNotFoundException)
                                {
                                    // Fallback if invalid timezone string
                                    siteTimeZone = TimeZoneInfo.FindSystemTimeZoneById("AUS Eastern Standard Time");
                                }
                                catch (InvalidTimeZoneException)
                                {
                                    siteTimeZone = TimeZoneInfo.FindSystemTimeZoneById("AUS Eastern Standard Time");
                                }

                                DateTime currentTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, siteTimeZone);



                                TimeSpan offset = siteTimeZone.GetUtcOffset(serverTimeUtc);

                                // Format the offset to display as +HH:mm or -HH:mm
                                string offsetString = (offset >= TimeSpan.Zero ? "+" : "-") + offset.ToString(@"hh\:mm");

                                // Convert UTC time to site's local time using the offset
                                DateTime siteLocalTime2 = serverTimeUtc.Add(offset);

                                // Convert server time (UTC) to site's local time
                                DateTime siteLocalTime = TimeZoneInfo.ConvertTimeFromUtc(serverTimeUtc, siteTimeZone);



                                //DateTime perthLocalTime = TimeZoneInfo.ConvertTimeFromUtc(siteLocalTime, siteTimeZone);

                                if (siteLocalTime >= dateTime && siteLocalTime <= dateendTime)
                                {
                                    //Commneted for fix the time zone issue
                                    //if (DateTime.Now >= dateTime && DateTime.Now <= dateendTime)
                                    //{
                                    /* Check if anylogbook entery exits in that timing */
                                    /* 13-Aug-2026: window widened for guards who arrive early - see
                                       GetNoGuardEvidenceWindowStart for the reason and the safeguard. */
                                    var evidenceWindowStart = GetNoGuardEvidenceWindowStart(manning.SettingsId, manning.Id, manning.EmpHoursStart, dateTime);
                                    bool iflogbookentryexist = HasLogbookEntryInWindow(manning.ClientSiteKpiSetting.ClientSiteId, shiftDate, evidenceWindowStart, dateendTime, siteTimeZone);

                                    if (!iflogbookentryexist)
                                    {
                                        var radioChecklist = _context.ClientSiteRadioChecksActivityStatus.Where(z => z.GuardId == 4 && z.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && z.GuardLoginTime != null && z.NotificationType == 1)
                                          .ToList();
                                        if (radioChecklist.Count == 0)
                                        {
                                            /* Check if any off duty status checked for this row */
                                            var rcOffDutyStatus = _context.ClientSiteRadioChecks.Where(z => z.GuardId == 4 && z.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && (z.CheckedAt.Date == DateTime.Today.Date || z.CheckedAt.Date == shiftDate) && z.Status == "Off Duty")
                                          .ToList();
                                            if (rcOffDutyStatus.Count == 0)
                                            {
                                                if (!CheckIfAnyEntryexistInRadioCheckStatus(manning.ClientSiteKpiSetting.ClientSiteId))
                                                {
                                                    /* check if any RC status from CRO for this No Gaurd on duty if exist no need to show 04/12/2024 dileep */
                                                    if (!checkIfStatusUpdatedByCROforNoGaurdOnDuty(manning.ClientSiteKpiSetting.ClientSiteId))
                                                    {
                                                        var clientsiteRadioCheck = new ClientSiteRadioChecksActivityStatus()
                                                        {
                                                            ClientSiteId = manning.ClientSiteKpiSetting.ClientSiteId,
                                                            GuardId = 4,/* temp Guard(bruno) Id because forgin key  is set*/
                                                            GuardLoginTime = GetShiftTime(shiftDate, manning.EmpHoursStart),/* Expected Time for Login
                                                /* New Field Added for NotificationType only for manning notification*/
                                                            NotificationType = 1,
                                                            /* added for show the crm CrmSupplier deatils in the 'no guard on duty' */
                                                            CRMSupplier = manning.CrmSupplier,
                                                            UTCOffset = "ETA was " + manning.EmpHoursStart + " GMT (" + offsetString.ToString() + ")",
                                                            GuardLoginTimeZoneShort = offsetString.ToString(),
                                                        };
                                                        _context.ClientSiteRadioChecksActivityStatus.Add(clientsiteRadioCheck);
                                                        _context.SaveChanges();

                                                        CreateLogBookStampForNoGuard(manning.ClientSiteKpiSetting.ClientSiteId, dateTime, dateendTime, shiftDate);

                                                    }

                                                }

                                            }
                                        }
                                    }
                                }

                            }
                            else
                            {
                                /* if login  found  remove the notification*/
                                var notificationCountIsZero = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).Count() == 0;
                                if (!notificationCountIsZero)
                                {
                                    /* Remove notification because login found */
                                    var notificationDetails = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1);
                                    _context.ClientSiteRadioChecksActivityStatus.RemoveRange(notificationDetails);
                                    _context.SaveChanges();
                                }
                            }

                        }

                    }

                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing site {manning.ClientSiteKpiSetting?.ClientSiteId}: ");
                    }

                }
            }
            catch (Exception ex)
            {

            }
        }


        public void AdhocShiftMessage(DayOfWeek currentDay)
        {
            var currentDate = DateTime.Today; // Get the current date
            /* remove all the manning notification end */

            /* get the manning details corresponding to the currentDay*/
            /* type 2 for avoid petrol car*/
            /*IsPHO check if its a public holyday */
            /*ScheduleisActive activate for particular  Site*/

            // Fetch PH states today to skip adhoc shifts for those states - Added 2026-05-06 to ensure state-specific PH timing is used instead
            var phStatesToday = GetStatesWithPublicHoliday(DateTime.Today);

            var clientSiteManningKpiSettings = _context.ClientSiteManningKpiSettingsADHOC
            .Include(x => x.ClientSiteKpiSetting).ThenInclude(x => x.ClientSite)
            .Where(x =>
                x.WeekDay == currentDay &&
                x.Type == "2" &&
                x.IsPHO != 1 &&
                x.IsExtraShiftEnabled == true &&
                x.WeekAdhocToBeValid.HasValue && // Check if WeekAdhocToBeValid has a value
                currentDate >= x.WeekAdhocToBeValid.Value && // Check start of week
                currentDate <= x.WeekAdhocToBeValid.Value.AddDays(6)) // Check end of week
            .ToList();
            foreach (var manning in clientSiteManningKpiSettings)
            {
                // Skip adhoc shift if today is a public holiday for this site's state - Added 2026-05-06
                var siteState = manning.ClientSiteKpiSetting?.ClientSite?.State?.Trim().ToUpper();
                if (phStatesToday.Contains("ALL") || (!string.IsNullOrEmpty(siteState) && phStatesToday.Contains(siteState)))
                {
                    continue;
                }
                if (manning.EmpHoursStart != null && manning.EmpHoursEnd != null)
                {
                    /* Check the number of logins */
                    var numberOfLogin = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == null).Count() == 0;
                    if (numberOfLogin)
                    {    /* No login found */
                        /* find the emp Hours  Start time -5 (ie show notification 5 min before the guard login in the site) */
                        var dateTime = DateTime.ParseExact(manning.EmpHoursStart, "H:mm", null, System.Globalization.DateTimeStyles.None).AddMinutes(-5);
                        var dateendTime = DateTime.ParseExact(manning.EmpHoursEnd, "H:mm", null, System.Globalization.DateTimeStyles.None).AddMinutes(1);

                        // Get the current server time (UTC)
                        DateTime serverTimeUtc = DateTime.UtcNow;
                        // Find the site's time zone (for example, W. Australia Standard Time)
                        TimeZoneInfo siteTimeZone = TimeZoneInfo.FindSystemTimeZoneById(manning.ClientSiteKpiSetting.TimezoneString);

                        TimeSpan offset = siteTimeZone.GetUtcOffset(serverTimeUtc);

                        // Format the offset to display as +HH:mm or -HH:mm
                        string offsetString = (offset >= TimeSpan.Zero ? "+" : "-") + offset.ToString(@"hh\:mm");

                        // Convert UTC time to site's local time using the offset
                        DateTime siteLocalTime2 = serverTimeUtc.Add(offset);

                        // Convert server time (UTC) to site's local time
                        DateTime siteLocalTime = TimeZoneInfo.ConvertTimeFromUtc(serverTimeUtc, siteTimeZone);



                        //DateTime perthLocalTime = TimeZoneInfo.ConvertTimeFromUtc(siteLocalTime, siteTimeZone);

                        if (siteLocalTime >= dateTime && siteLocalTime <= dateendTime)
                        {
                            //Commneted for fix the time zone issue
                            //if (DateTime.Now >= dateTime && DateTime.Now <= dateendTime)
                            //{
                            /* Check if anylogbook entery exits in that timing */
                            /* 13-Aug-2026: window widened for guards who arrive early - see
                               GetNoGuardEvidenceWindowStart for the reason and the safeguard. */
                            var evidenceWindowStart = GetNoGuardEvidenceWindowStart(manning.SettingsId, 0, manning.EmpHoursStart, dateTime); /* adhoc rows live in a different table, so there is no Id to exclude */
                            var checkSiteLogBook = _context.ClientSiteLogBooks.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.Date == DateTime.Now.Date).ToList();
                            bool iflogbookentryexist = false;
                            foreach (var log in checkSiteLogBook)
                            {
                                var checklogbookEntryInSpecificTiming = _context.GuardLogs.Where(x => x.ClientSiteLogBookId == log.Id && x.EventType != (int)GuardLogEventType.NoGuardLogin && (x.EventDateTime >= evidenceWindowStart && x.EventDateTime <= dateendTime)).ToList();
                                if (checklogbookEntryInSpecificTiming.Count != 0)
                                {
                                    iflogbookentryexist = true;
                                }
                            }

                            if (!iflogbookentryexist)
                            {
                                var radioChecklist = _context.ClientSiteRadioChecksActivityStatus.Where(z => z.GuardId == 4 && z.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && z.GuardLoginTime != null && z.NotificationType == 1)
                                  .ToList();
                                if (radioChecklist.Count == 0)
                                {
                                    /* Check if any off duty status checked for this row */
                                    var rcOffDutyStatus = _context.ClientSiteRadioChecks.Where(z => z.GuardId == 4 && z.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && z.CheckedAt.Date == DateTime.Today.Date && z.Status == "Off Duty")
                                  .ToList();
                                    if (rcOffDutyStatus.Count == 0)
                                    {
                                        if (!CheckIfAnyEntryexistInRadioCheckStatus(manning.ClientSiteKpiSetting.ClientSiteId))
                                        {
                                            /* check if any RC status from CRO for this No Gaurd on duty if exist no need to show 04/12/2024 dileep */
                                            if (!checkIfStatusUpdatedByCROforNoGaurdOnDuty(manning.ClientSiteKpiSetting.ClientSiteId))
                                            {
                                                var clientsiteRadioCheck = new ClientSiteRadioChecksActivityStatus()
                                                {
                                                    ClientSiteId = manning.ClientSiteKpiSetting.ClientSiteId,
                                                    GuardId = 4,/* temp Guard(bruno) Id because forgin key  is set*/
                                                    GuardLoginTime = DateTime.ParseExact(manning.EmpHoursStart, "H:mm", null, System.Globalization.DateTimeStyles.None),/* Expected Time for Login
                                                /* New Field Added for NotificationType only for manning notification*/
                                                    NotificationType = 1,
                                                    /* added for show the crm CrmSupplier deatils in the 'no guard on duty' */
                                                    CRMSupplier = manning.CrmSupplier,
                                                    UTCOffset = "ETA was " + manning.EmpHoursStart + " GMT (" + offsetString.ToString() + ")",
                                                    GuardLoginTimeZoneShort = offsetString.ToString(),
                                                };
                                                _context.ClientSiteRadioChecksActivityStatus.Add(clientsiteRadioCheck);
                                                _context.SaveChanges();

                                                CreateLogBookStampForNoGuard(manning.ClientSiteKpiSetting.ClientSiteId, dateTime, dateendTime);

                                            }

                                        }

                                    }
                                }
                            }
                        }

                    }
                    else
                    {
                        /* if login  found  remove the notification*/
                        var notificationCountIsZero = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).Count() == 0;
                        if (!notificationCountIsZero)
                        {
                            /* Remove notification because login found */
                            var notificationDetails = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1);
                            _context.ClientSiteRadioChecksActivityStatus.RemoveRange(notificationDetails);
                            _context.SaveChanges();
                        }
                    }

                }
            }





        }
        // check a stting have a valid adhoc shift
        public bool CheckAdhocShift(int settingsId, DateTime dateToCheck)
        {
            bool IsAdhocShiftIsEnable = false;

            // Check if there are ad-hoc settings for the given settings ID
            if (HasAdHocSetting(settingsId))
            {
                var adhocShiftsForSettings = _context.ClientSiteManningKpiSettingsADHOC
                    .Where(setting =>
                        setting.SettingsId == settingsId && setting.IsExtraShiftEnabled == true)
                    .ToList();

                foreach (var shift in adhocShiftsForSettings)
                {
                    if (shift.WeekAdhocToBeValid.HasValue) // Check if nullable DateTime has a value
                    {
                        if (IsDateInAdHocWeek(shift.WeekAdhocToBeValid.Value, dateToCheck))
                        {
                            IsAdhocShiftIsEnable = true;
                            break; // No need to check further; one match is sufficient
                        }
                    }
                }
            }

            return IsAdhocShiftIsEnable;
        }

        static bool IsDateInAdHocWeek(DateTime startOfWeek, DateTime dateToCheck)
        {
            // End of the week is 6 days after the start
            DateTime endOfWeek = startOfWeek.AddDays(6);
            // Check if the date is within the range
            return dateToCheck >= startOfWeek && dateToCheck <= endOfWeek;
        }

        public bool HasAdHocSetting(int settingsId)
        {
            // Query the database for matching ad-hoc settings
            return _context.ClientSiteManningKpiSettingsADHOC
                .Any(setting =>
                    setting.SettingsId == settingsId && setting.IsExtraShiftEnabled == true);
        }


        public void CreateLogBookStampForNoGuard(int ClientSiteID, DateTime dateTime, DateTime dateendTime, DateTime? shiftDate = null)
        {
            /* Check if NoGuardLogin event type exists in the logbook for the date if not create entry */
            // Check if Logbook id exists for the date create new logbookid
            var logbookdate = DateTime.Today;
            var logbooktype = LogBookType.DailyGuardLog;
            //var logBookId = GetClientSiteLogBookIdByLogBookMaxID(ClientSiteID, logbooktype, out logbookdate);
            // The logbook of the day the shift belongs to
            var logBookId = _logbookDataService.GetNewOrExistingClientSiteLogBookId(ClientSiteID, logbooktype, shiftDate ?? logbookdate);
            var ClientSiteName = GetClientSites(ClientSiteID).FirstOrDefault().Name;
            var checklogbookEntry = _context.GuardLogs.Where(x => x.ClientSiteLogBookId == logBookId && x.EventType == (int)GuardLogEventType.NoGuardLogin).ToList();
            var subject = "No Guard on Duty";
            if (checklogbookEntry.Count < 1)
            {
                var guardLog = new GuardLog()
                {
                    ClientSiteLogBookId = logBookId,
                    EventDateTime = DateTime.Now,
                    Notes = subject,
                    EventType = (int)GuardLogEventType.NoGuardLogin,
                    IsSystemEntry = true,
                    PlayNotificationSound = false
                };
                // Site's own time and GMT label, not the server's
                var utcNow = DateTime.UtcNow;
                SiteTimeZoneHelper.SetSiteLocalTime(guardLog, GetSiteTimezoneString(ClientSiteID), utcNow);
                // Server already on another day: keep the entry inside its own logbook's day, or the logbook won't list it
                if (shiftDate.HasValue && shiftDate.Value.Date != logbookdate)
                    guardLog.EventDateTime = guardLog.EventDateTimeLocal.Value;
                SaveGuardLog(guardLog);

                // The control room logbook copy shows the control room's own time
                var controlRoomTime = new GuardLog();
                var controlRoomSiteId = _context.RadioCheckLogbookSiteDetails.Select(x => x.ClientSiteId).FirstOrDefault();
                SiteTimeZoneHelper.SetSiteLocalTime(controlRoomTime, GetSiteTimezoneString(controlRoomSiteId), utcNow);
                LogBookEntryFromRcControlRoomMessages(0, 0, subject, ClientSiteName, IrEntryType.Alarm, 1, 0, controlRoomTime);
            }
        }

        private string GetSiteTimezoneString(int clientSiteId)
        {
            return _context.ClientSiteKpiSettings
                .Where(x => x.ClientSiteId == clientSiteId)
                .Select(x => x.TimezoneString)
                .FirstOrDefault();
        }



        /* ----------------------------------------------------------------------------
           Added 13-Aug-2026 - fixes false "No Guard on Duty" alarms for early arrivals.

           WHY IT CHANGED
           The manning check only counted logbook entries from 5 minutes before the shift
           start (dateTime = EmpHoursStart - 5 min). A guard who arrived earlier than that
           logged in, wrote his start-of-shift note, and had nothing left to do by the time
           the window opened - so the check found nothing and raised the alarm while he was
           standing on site.

           Real case, site 882 (MAXCON - South Melbourne 253), Thu 13-Aug-2026:
               shift start 18:00  ->  old window opened 17:55
               17:19:17  Logbook Logged In
               17:30:00  "I started shift I am onsite, all is Ok"
               17:59:27  system stamped "No Guard on Duty"
           The check was correct; the window it was given was too narrow to see him.

           WHAT CHANGED
           The logbook check now looks back NoGuardEarlyArrivalLookbackMinutes further,
           but ONLY when the site was genuinely empty beforehand - that is, no other
           manning block for the same site finishes within NoGuardPrecedingShiftGapMinutes
           of this block's start. Sites running back-to-back shifts over midnight (41 of
           them when this was written, e.g. a block ending 23:59 followed by one starting
           00:01) keep the original 5 minute window, so an outgoing guard's entries can
           never be mistaken for the incoming guard arriving.

           MEASURED IMPACT (7 days to 13-Aug-2026: 127 alarms raised)
               99  had no site activity at all in the preceding 4 hours - genuine, unaffected
                5  had activity within 30 min  - the false alarms this suppresses
                6  had activity 31-60 min before - still alarm at the current 30 min setting
           This can only ever suppress an alarm when the site was empty and someone has
           since logged activity. It cannot hide a genuine no-show.

           The two values below are deliberately in code, not appsettings.
           ---------------------------------------------------------------------------- */
        private const int NoGuardEarlyArrivalLookbackMinutes = 30;
        private const int NoGuardPrecedingShiftGapMinutes = 60;

        /* Returns the time from which logbook activity counts as proof a guard is on site.
           Falls back to the original window whenever another shift at the same site ends
           close before this one begins, or if anything cannot be parsed. */
        private DateTime GetNoGuardEvidenceWindowStart(int settingsId, int excludeManningId, string empHoursStart, DateTime shiftWindowStart)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(empHoursStart))
                    return shiftWindowStart;

                if (!DateTime.TryParseExact(empHoursStart, "H:mm", null,
                        System.Globalization.DateTimeStyles.None, out var parsedStart))
                    return shiftWindowStart;

                var startMinuteOfDay = (int)parsedStart.TimeOfDay.TotalMinutes;

                /* Every other block for the same site. Shift patterns repeat daily, so a
                   block belonging to the previous day counts too - that is exactly the
                   23:59 -> 00:01 handover we must not widen. */
                var otherShiftEndTimes = _context.ClientSiteManningKpiSettings
                    .Where(x => x.SettingsId == settingsId
                                && x.Id != excludeManningId
                                && x.Type == "2"
                                && x.EmpHoursEnd != null
                                && x.EmpHoursEnd != "")
                    .Select(x => x.EmpHoursEnd)
                    .ToList();

                foreach (var endTime in otherShiftEndTimes)
                {
                    if (!DateTime.TryParseExact(endTime, "H:mm", null,
                            System.Globalization.DateTimeStyles.None, out var parsedEnd))
                        continue;

                    /* How long before this block starts does the other block finish,
                       wrapping over midnight. 23:59 before a 00:01 start gives 2. */
                    var minutesBefore = (startMinuteOfDay - (int)parsedEnd.TimeOfDay.TotalMinutes + 1440) % 1440;

                    if (minutesBefore < NoGuardPrecedingShiftGapMinutes)
                        return shiftWindowStart;
                }

                return shiftWindowStart.AddMinutes(-NoGuardEarlyArrivalLookbackMinutes);
            }
            catch
            {
                /* Never let this stop the manning run - keep the previous behaviour. */
                return shiftWindowStart;
            }
        }

        /* in some time the no guard shows when guard is active in the two hour list
         * this function will check if any Activity Status in the radio status list 
         */
        public bool CheckIfAnyEntryexistInRadioCheckStatus(int ClientSiteId)
        {
            var numberofactiveRowExistintheRadioStatus = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == ClientSiteId && x.GuardLoginTime == null).ToList();
            if (numberofactiveRowExistintheRadioStatus.Count != 0)
            {
                return true;

            }
            else
            {
                return false;
            }

        }

        /* if cro maid any commnents no need to show */
        public bool checkIfStatusUpdatedByCROforNoGaurdOnDuty(int ClientSiteId)
        {
            var numberofRcStatusExistForThisSite = _context.ClientSiteRadioChecks.Where(x => x.ClientSiteId == ClientSiteId && x.GuardId == 4).ToList();
            if (numberofRcStatusExistForThisSite.Count != 0)
            {
                return true;

            }
            else
            {
                return false;
            }

        }


        public void GetGuardManningDetailsForPublicHolidays()
        {
            try
            {
                //Check today is a public Holiday for each site specifically - Updated 2026-05-06 to fix state demarcation issues
                var today = DateTime.Today;
                var phStates = new[] { today.AddDays(-1), today, today.AddDays(1) }
                    .ToDictionary(d => d, d => GetStatesWithPublicHoliday(d));

                if (phStates.Values.Any(x => x.Count != 0))
                {
                    /* get the manning details for public holdday*/
                    /* type 2 for avoid petrol car*/
                    /*IsPHO check if its a public holyday */
                    /*ScheduleisActive activate for particular  Site*/
                    var clientSiteManningKpiSettings = _context.ClientSiteManningKpiSettings.Include(x => x.ClientSiteKpiSetting).ThenInclude(x => x.ClientSite).
                        Where(x => x.Type == "2" && x.IsPHO == 1 && x.EmpHoursStart != null && x.EmpHoursEnd != null && x.ClientSiteKpiSetting.ScheduleisActive == true).ToList();
                    foreach (var (manning, shiftDate) in clientSiteManningKpiSettings
                        .SelectMany(m => GetShiftDates(m.ClientSiteKpiSetting?.TimezoneString).Select(d => (m, d))))
                    {
                        // Only process if today is actually a public holiday for this site's state - Added 2026-05-06
                        var phStatesToday = phStates.TryGetValue(shiftDate, out var states) ? states : new List<string>();
                        var siteState = manning.ClientSiteKpiSetting?.ClientSite?.State?.Trim().ToUpper();
                        if (!(phStatesToday.Contains("ALL") || (!string.IsNullOrEmpty(siteState) && phStatesToday.Contains(siteState))))
                        {
                            continue;
                        }
                        if (manning.EmpHoursStart != null && manning.EmpHoursEnd != null)
                        {
                            /* Check the number of logins in Rc status */
                            var numberOfLogin = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == null).Count() == 0;
                            if (numberOfLogin)
                            {
                                /* No login found */
                                /* find the emp Hours  Start time -5 (ie show notification 5 min before the guard login in the site) */
                                var dateTime = GetShiftTime(shiftDate, manning.EmpHoursStart).AddMinutes(-5);
                                var dateendTime = GetShiftTime(shiftDate, manning.EmpHoursEnd).AddMinutes(1);

                                // Get the current server time (UTC)
                                DateTime serverTimeUtc = DateTime.UtcNow;
                                // Find the site's time zone (for example, W. Australia Standard Time)
                                TimeZoneInfo siteTimeZone = SiteTimeZoneHelper.Resolve(manning.ClientSiteKpiSetting.TimezoneString);


                                TimeSpan offset = siteTimeZone.GetUtcOffset(serverTimeUtc);

                                string offsetString = (offset >= TimeSpan.Zero ? "+" : "-") + offset.ToString(@"hh\:mm");
                                // Convert UTC time to site's local time using the offset
                                DateTime siteLocalTime2 = serverTimeUtc.Add(offset);

                                // Convert server time (UTC) to site's local time
                                DateTime siteLocalTime = TimeZoneInfo.ConvertTimeFromUtc(serverTimeUtc, siteTimeZone);

                                //DateTime perthLocalTime = TimeZoneInfo.ConvertTimeFromUtc(siteLocalTime, siteTimeZone);



                                //if (DateTime.Now >= dateTime && DateTime.Now <= dateendTime)
                                //{
                                if (siteLocalTime >= dateTime && siteLocalTime <= dateendTime)
                                {

                                    /* Check if anylogbook entery exits in that timing */
                                    /* 13-Aug-2026: window widened for guards who arrive early - see
                                       GetNoGuardEvidenceWindowStart for the reason and the safeguard. */
                                    var evidenceWindowStart = GetNoGuardEvidenceWindowStart(manning.SettingsId, manning.Id, manning.EmpHoursStart, dateTime);
                                    bool iflogbookentryexist = HasLogbookEntryInWindow(manning.ClientSiteKpiSetting.ClientSiteId, shiftDate, evidenceWindowStart, dateendTime, siteTimeZone);

                                    if (!iflogbookentryexist)
                                    {
                                        var radioChecklist = _context.ClientSiteRadioChecksActivityStatus.Where(z => z.GuardId == 4 && z.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && z.GuardLoginTime != null && z.NotificationType == 1)
                                          .ToList();
                                        if (radioChecklist.Count == 0)
                                        {
                                            /* Check if any off duty status checked for this row */
                                            var rcOffDutyStatus = _context.ClientSiteRadioChecks.Where(z => z.GuardId == 4 && z.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && (z.CheckedAt.Date == DateTime.Today.Date || z.CheckedAt.Date == shiftDate) && z.Status == "Off Duty")
                                          .ToList();
                                            if (rcOffDutyStatus.Count == 0)
                                            {
                                                if (!CheckIfAnyEntryexistInRadioCheckStatus(manning.ClientSiteKpiSetting.ClientSiteId))
                                                {
                                                    var clientsiteRadioCheck = new ClientSiteRadioChecksActivityStatus()
                                                    {
                                                        ClientSiteId = manning.ClientSiteKpiSetting.ClientSiteId,
                                                        GuardId = 4,/* temp Guard(bruno) Id because forgin key  is set*/
                                                        GuardLoginTime = GetShiftTime(shiftDate, manning.EmpHoursStart),/* Expected Time for Login
                                                /* New Field Added for NotificationType only for manning notification*/
                                                        NotificationType = 1,
                                                        /* added for show the crm CrmSupplier deatils in the 'no guard on duty' - Fixed 2026-05-06 */
                                                        CRMSupplier = manning.CrmSupplier,
                                                        UTCOffset = "ETA was " + manning.EmpHoursStart + " GMT (" + offsetString.ToString() + ")",
                                                        GuardLoginTimeZoneShort = offsetString.ToString(),
                                                    };
                                                    _context.ClientSiteRadioChecksActivityStatus.Add(clientsiteRadioCheck);
                                                    _context.SaveChanges();

                                                }
                                            }
                                        }
                                    }
                                }

                            }
                            else
                            {
                                /* if login  found  remove the notification*/
                                var notificationCountIsZero = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).Count() == 0;
                                if (!notificationCountIsZero)
                                {
                                    /* Remove notification because login found */
                                    var notificationDetails = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == manning.ClientSiteKpiSetting.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1);
                                    _context.ClientSiteRadioChecksActivityStatus.RemoveRange(notificationDetails);
                                    _context.SaveChanges();
                                }
                            }

                        }

                    }
                }




            }
            catch (Exception ex)
            {

            }
        }



        public void RemoveGuardLoginFromdifferentSites()
        {

            /* this function is used to remove the guard login in diffrent sites
             only latest login details needed
             */
            /* find the gurads login in diffrent sites */
            var duplicates = _context.ClientSiteRadioChecksActivityStatus.
            Where(x => x.GuardLoginTime != null && x.NotificationType == null).
            GroupBy(p => new { p.GuardId })
            .Where(group => group.Count() > 1)
            .Select(g => new
            {
                GuardId = g.Key.GuardId,
                Count = g.Count()
            }).ToList();

            if (duplicates.Count != 0)
            {
                foreach (var li in duplicates)
                {
                    /* find the latest login not to remove */
                    var latestItemsNottoRemove = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardLoginTime != null && x.NotificationType == null && x.GuardId == li.GuardId).OrderByDescending(x => x.GuardLoginTime).FirstOrDefault();
                    if (latestItemsNottoRemove != null)
                    {
                        /* list to remove */
                        var listtoremove = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardLoginTime != null && x.NotificationType == null && x.GuardId == li.GuardId && x.ClientSiteId != latestItemsNottoRemove.ClientSiteId).ToList();

                        if (listtoremove.Count > 0)

                            foreach (var removeItems in listtoremove)
                            {
                                var activitesToRemove = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardId == removeItems.GuardId && x.ClientSiteId == removeItems.ClientSiteId).FirstOrDefault();
                                _context.ClientSiteRadioChecksActivityStatus.Remove(activitesToRemove);
                                _context.SaveChanges();

                            }

                    }

                }
            }


        }
        public void RemoveTheeRadioChecksActivityWithNotifcationtypeOne(int ClientSiteId)
        {
            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == ClientSiteId && x.NotificationType == 1).ToList();
            if (clientSiteRadioCheckActivityStatusToDelete.Count != 0)
            {
                _context.RemoveRange(clientSiteRadioCheckActivityStatusToDelete);
                _context.SaveChanges();
            }

        }

        public void RemoveClientSiteRadioChecksGreaterthanTwoHours()
        {
            var clientSiteRadioChecksToDelete = _context.ClientSiteRadioChecks.Where(x => 1 == 1).ToList();
            if (clientSiteRadioChecksToDelete == null)
            {
                throw new InvalidOperationException();
            }
            else
            {
                foreach (var item in clientSiteRadioChecksToDelete)
                {


                    var isActive = (DateTime.Now - item.CheckedAt).TotalHours < 3;
                    if (!isActive)
                    {
                        /* check any active row exist */
                        var checkIfExistAnyActiveRow = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.ClientSiteId == item.ClientSiteId && x.GuardId == item.GuardId &&
                         (x.LastIRCreatedTime != null || x.LastKVCreatedTime != null || x.LastLBCreatedTime != null || x.LastSWCreatedTime != null)).ToList();

                        if (checkIfExistAnyActiveRow.Count == 0)
                        {
                            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecks.Where(x => x.Id == item.Id);
                            if (clientSiteRadioCheckActivityStatusToDelete == null)
                                throw new InvalidOperationException();
                            else

                            {
                                _context.RemoveRange(clientSiteRadioCheckActivityStatusToDelete);
                                _context.SaveChanges();
                            }

                        }


                    }
                }
            }
        }

        /* New Change by dileep for P4 task 17 end */




        //code added to save Duress radio check start
        public void SaveRadioCheckDuress(string UserID)
        {
            _context.RadioCheckDuress.Add(new RadioCheckDuress()
            {
                UserID = Convert.ToInt32(UserID),
                IsActive = true,
                CurrentDateTime = DateTime.Today
            });
            _context.SaveChanges();
        }
        public bool IsRadiocheckDuressEnabled(int UserID)
        {
            return _context.RadioCheckDuress
        .Where(z => z.UserID == UserID)
        .OrderByDescending(z => z.Id)
        .Select(z => z.IsActive)
        .LastOrDefault();
        }
        public int UserIDDuress(int UserID)
        {
            return _context.RadioCheckDuress
        .Where(z => z.UserID == UserID)
        .OrderByDescending(z => z.Id)
        .Select(z => z.UserID)
        .LastOrDefault();
        }


        //listing clientsites for radio check
        public List<ClientSite> GetClientSites(int? Id)
        {
            return _context.ClientSites
                .Where(x => !Id.HasValue || (Id.HasValue && x.Id == Id.Value)).ToList();

        }
        public List<ClientSiteSmartWand> GetClientSiteSmartWands(int? clientSiteId)
        {
            return _context.ClientSiteSmartWands
                .Where(x => (!clientSiteId.HasValue || (clientSiteId.HasValue && x.ClientSiteId == clientSiteId.Value))
                            && x.ClientSite.IsActive == true && x.IsDeleted == false)
                .Include(x => x.ClientSite)
                .ToList();
        }
        public int GetGuardLoginId(int guardId, DateTime date)
        {
            return _context.GuardLogins
                 .Where(z => z.GuardId == guardId && z.OnDuty.Date == date.Date).Max(x => x.Id);
        }
        public List<GuardLogin> GetGuardLoginsByClientSiteId(int? clientsiteId, DateTime date)
        {
            var guarlogins = _context.GuardLogins.Where(z => (!clientsiteId.HasValue || z.ClientSiteId == clientsiteId) && z.OnDuty.Date == date.Date).ToList();

            foreach (var item in guarlogins)
            {
                item.Guard = GetGuards(item.GuardId);
            }
            return guarlogins;
        }
        //for active guards-start

        public void SaveClientSiteRadioCheckNew(ClientSiteRadioCheck clientSiteRadioCheck, GuardLog tmzdata, int controlroomGuardLoginId)
        {
            // Clean up visual prefix if present (e.g. [🔴 1] Status Name -> Status Name) - 05-05-2024
            if (!string.IsNullOrEmpty(clientSiteRadioCheck.Status) && clientSiteRadioCheck.Status.StartsWith("[") && clientSiteRadioCheck.Status.Contains("]"))
            {
                clientSiteRadioCheck.Status = clientSiteRadioCheck.Status.Substring(clientSiteRadioCheck.Status.IndexOf("]") + 1).Trim();
            }

            try
            {

                var clientSiteRcStatus = _context.ClientSiteRadioChecks.Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId);
                /* remove the Pervious Status*/
                if (clientSiteRcStatus != null)
                {
                    _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                    var colorId = _context.RadioCheckStatus.Where(x => x.Id == clientSiteRadioCheck.RadioCheckStatusId).FirstOrDefault().RadioCheckStatusColorId;

                    // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- Start -- added by Binoy - 02-02-2024
                    // To Log the entry to the last logbook id of the client.
                    var logbookdate = DateTime.Today;
                    var logbooktype = LogBookType.DailyGuardLog;
                    var logBookId = GetClientSiteLogBookIdByLogBookMaxID(clientSiteRadioCheck.ClientSiteId, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                    var logbook = _context.ClientSiteLogBooks.SingleOrDefault(z => z.Id == logBookId);
                    // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- End -- added by Binoy - 02-02-2024

                    if (colorId != null)
                    {
                        var color = _context.RadioCheckStatusColor.Where(x => x.Id == colorId).FirstOrDefault().Name;
                        // if (clientSiteRadioCheck.Status == "Off Duty") -commenting temporarily
                        //if (color == "Red 1")
                        if (colorId == 1)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Guard[" + guardInitials + "] did not logoff and Control Room had to correct",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);

                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }

                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Guard[" + guardInitials + "] did not logoff and Control Room had to correct",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Normal,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }





                                var ClientSiteRadioChecksActivityDetails = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null);
                                foreach (var ClientSiteRadioChecksActivity in ClientSiteRadioChecksActivityDetails)
                                {
                                    ClientSiteRadioChecksActivity.GuardLogoutTime = DateTime.Now;
                                    UpdateRadioChecklistLogOffEntry(ClientSiteRadioChecksActivity);


                                    _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);


                                    /* Update Radio check status logOff*/

                                }

                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();
                            }
                            else
                            {
                                // Modify: No Guard logbook entry - 05-05-2024 - Reason: RED 1 should log to both Site and Control Room logbooks.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Remove the Notification Row */
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                            }

                        }
                        //else if (color == "Red 2")
                        else if (colorId == 2)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        //GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and no answer.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }

                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            //GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            //  Notes = "Control Room tried to contact Guard[" + guardInitials + "] and no answer.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }






                                _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                                _context.SaveChanges();

                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();
                            }
                            else
                            {
                                // Modify: No Guard alarm persistence and logbook entry - 05-05-2024 - Reason: RED 2 is "No Change to Status" and should not clear NO GUARD alert.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Commented out to persist NO GUARD alarm - 05-05-2024 */
                                /*
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                                */
                            }

                        }
                        //else if (color == "Red 3")
                        else if (colorId == 3)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        //GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            //  GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }

                                        }

                                    }

                                }
                                _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                                _context.SaveChanges();

                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();
                            }
                            else
                            {
                                // Modify: No Guard alarm persistence and logbook entry - 05-05-2024 - Reason: RED 3 is "No Change to Status" and should not clear NO GUARD alert.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Commented out to persist NO GUARD alarm - 05-05-2024 */
                                /*
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                                */
                            }

                        }
                        else if (colorId == 4)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }
                                _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                                _context.SaveChanges();

                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                            }
                            else
                            {
                                // Modify: No Guard logbook entry - 05-05-2024 - Reason: GREEN 1 should log to both Site and Control Room logbooks.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Remove the Notification Row */
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                            }

                        }
                        else if (colorId == 5)
                        {

                            var DuressEnabledUpdate = _context.ClientSiteDuress.Where(z => z.ClientSiteId == clientSiteRadioCheck.ClientSiteId);
                            //DuressEnabledUpdate.IsEnabled = false;
                            _context.ClientSiteDuress.RemoveRange(DuressEnabledUpdate);
                            /* remove Duressbutton Status from RadioCheckPushMessages*/
                            UpdateDuressButtonAcknowledged(clientSiteRadioCheck.ClientSiteId);


                            var guardLoginId = _context.GuardLogins
                            .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                            if (guardLoginId != null)
                            {
                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    GuardLoginId = guardLoginId.Id,
                                    EventDateTime = DateTime.Now,
                                    //Notes = "Duress Alarm De-Activated by Control Room",
                                    Notes = clientSiteRadioCheck.Status,

                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true


                                };
                                SaveGuardLog(guardLog);
                                if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                {
                                    var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                    if (guardLoginToUpdate != null)
                                    {
                                        guardLoginToUpdate.OffDuty = DateTime.Now;
                                        _context.SaveChanges();
                                    }
                                }



                            }
                            else
                            {
                                var latestRecord = _context.GuardLogins
                                .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                .OrderByDescending(r => r.Id)
                                 .FirstOrDefault();
                                if (latestRecord != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = latestRecord.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Duress Alarm De-Activated by Control Room",
                                        Notes = clientSiteRadioCheck.Status,
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);


                                }

                            }


                            /* linked duress De-Activated Start */
                            var ifSiteisLinkedDuressSite = checkIfASiteisLinkedDuress(clientSiteRadioCheck.ClientSiteId);
                            if (ifSiteisLinkedDuressSite.Count != 0)
                            {   /*get all linked duress sites */
                                var allLinkedSites = getallClientSitesLinkedDuress(clientSiteRadioCheck.ClientSiteId);
                                if (allLinkedSites.Count != 0)
                                {

                                    foreach (var linkedSite in allLinkedSites)
                                    {
                                        /* avoid Repete entery for duress enabled site */
                                        if (linkedSite.ClientSiteId != clientSiteRadioCheck.ClientSiteId)
                                        {


                                            LogBookEntryFromRcControlRoomMessages(0, clientSiteRadioCheck.GuardId, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                            var DuressEnabledUpdateLinked = _context.ClientSiteDuress.Where(z => z.ClientSiteId == linkedSite.ClientSiteId && z.LinkedDuressParentSiteId == clientSiteRadioCheck.ClientSiteId && z.IsLinkedDuressParentSite == 0);
                                            //DuressEnabledUpdate.IsEnabled = false;
                                            _context.ClientSiteDuress.RemoveRange(DuressEnabledUpdateLinked);
                                            /* remove Duressbutton Status from RadioCheckPushMessages*/
                                            UpdateDuressButtonAcknowledged(linkedSite.ClientSiteId);

                                            var logBookIdLinked = GetClientSiteLogBookIdGloablmessage(linkedSite.ClientSiteId, LogBookType.DailyGuardLog, logbookdate);

                                            // var logBookIdLinked = GetClientSiteLogBookIdByLogBookMaxID(linkedSite.ClientSiteId, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                                            var logbookLinked = _context.ClientSiteLogBooks.SingleOrDefault(z => z.Id == logBookIdLinked);
                                            var guardLoginIdLinked = _context.GuardLogins
                            .FirstOrDefault(z => z.ClientSiteLogBookId == logBookIdLinked && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                            if (guardLoginIdLinked != null)
                                            {
                                                var guardLog = new GuardLog()
                                                {
                                                    ClientSiteLogBookId = logBookIdLinked,
                                                    GuardLoginId = guardLoginIdLinked.Id,
                                                    EventDateTime = DateTime.Now,
                                                    //Notes = "Duress Alarm De-Activated by Control Room",
                                                    Notes = clientSiteRadioCheck.Status,
                                                    IrEntryType = IrEntryType.Notification,
                                                    IsSystemEntry = true,
                                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                                    PlayNotificationSound = true


                                                };
                                                SaveGuardLog(guardLog);



                                            }
                                            else
                                            {

                                                var guardLog = new GuardLog()
                                                {
                                                    ClientSiteLogBookId = logBookIdLinked,
                                                    GuardLoginId = null,
                                                    EventDateTime = DateTime.Now,
                                                    //Notes = "Duress Alarm De-Activated by Control Room",
                                                    Notes = clientSiteRadioCheck.Status,
                                                    IrEntryType = IrEntryType.Notification,
                                                    IsSystemEntry = true,
                                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                                    PlayNotificationSound = true

                                                };
                                                SaveGuardLog(guardLog);




                                            }

                                        }
                                    }

                                }

                            }

                            /* linked duress De-Activated end*/



                            _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                            _context.SaveChanges();

                            _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                            _context.SaveChanges();

                        }
                        else if (colorId == 6)
                        {
                            /* New code for fixing the issue p4#129 */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }
                                _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                                _context.SaveChanges();
                                /* Remove the falt log assuming that the last one, that may change  */



                                var latestRadioChecksActivityRecord = _context.ClientSiteRadioChecksActivityStatus
                                .Where(x => x.ClientSiteId == clientSiteRadioCheck.ClientSiteId
                                         && x.GuardId == clientSiteRadioCheck.GuardId).ToList();


                                if (latestRadioChecksActivityRecord != null)
                                {
                                    _context.ClientSiteRadioChecksActivityStatus.RemoveRange(latestRadioChecksActivityRecord);
                                }

                            }
                            else
                            {
                                // Modify: No Guard logbook entry - 05-05-2024 - Reason: RED 4 should log to both Site and Control Room logbooks.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Remove the Notification Row */
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                            }
                        }
                        else
                        {
                            _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                            _context.SaveChanges();


                        }

                    }
                    else
                    {

                        _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                        _context.SaveChanges();
                    }
                }

                else
                {



                    var colorId = _context.RadioCheckStatus.Where(x => x.Id == clientSiteRadioCheck.RadioCheckStatusId).FirstOrDefault().RadioCheckStatusColorId;

                    // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- Start -- added by Binoy - 02-02-2024
                    // To Log the entry to the last logbook id of the client.
                    var logbookdate = DateTime.Today;
                    var logbooktype = LogBookType.DailyGuardLog;
                    var logBookId = GetClientSiteLogBookIdByLogBookMaxID(clientSiteRadioCheck.ClientSiteId, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                    var logbook = _context.ClientSiteLogBooks.SingleOrDefault(z => z.Id == logBookId);
                    // Task p6#73_TimeZone_Midnight_Perth_CreateEntryAfterMidnight issue -- End -- added by Binoy - 02-02-2024

                    if (colorId != null)
                    {
                        var color = _context.RadioCheckStatusColor.Where(x => x.Id == colorId).FirstOrDefault().Name;
                        // if (clientSiteRadioCheck.Status == "Off Duty") -commenting temporarily
                        //if (color == "Red 1")
                        if (colorId == 1)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Guard[" + guardInitials + "] did not logoff and Control Room had to correct",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);

                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }

                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Guard[" + guardInitials + "] did not logoff and Control Room had to correct",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Normal,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }



                                var ClientSiteRadioChecksActivityDetails = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null);
                                foreach (var ClientSiteRadioChecksActivity in ClientSiteRadioChecksActivityDetails)
                                {
                                    ClientSiteRadioChecksActivity.GuardLogoutTime = DateTime.Now;
                                    UpdateRadioChecklistLogOffEntry(ClientSiteRadioChecksActivity);




                                    /* Update Radio check status logOff*/

                                }


                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                            }
                            else
                            {
                                // Modify: No Guard logbook entry - 05-05-2024 - Reason: RED 1 should log to both Site and Control Room logbooks.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Remove the Notification Row */
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                            }

                        }
                        //else if (color == "Red 2")
                        else if (colorId == 2)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        //GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and no answer.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }

                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            //GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            //  Notes = "Control Room tried to contact Guard[" + guardInitials + "] and no answer.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }







                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                            }
                            else
                            {
                                // Modify: No Guard alarm persistence and logbook entry - 05-05-2024 - Reason: RED 2 is "No Change to Status" and should not clear NO GUARD alert.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Commented out to persist NO GUARD alarm - 05-05-2024 */
                                /*
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                                */
                            }

                        }
                        //else if (color == "Red 3")
                        else if (colorId == 3)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        //GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            //  GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }

                                        }

                                    }

                                }





                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();
                            }
                            else
                            {
                                // Modify: No Guard alarm persistence and logbook entry - 05-05-2024 - Reason: RED 3 is "No Change to Status" and should not clear NO GUARD alert.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Commented out to persist NO GUARD alarm - 05-05-2024 */
                                /*
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                                */
                            }

                        }
                        else if (colorId == 4)
                        {
                            /* Check if Manning type notfication */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();

                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }






                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                            }
                            else
                            {
                                // Modify: No Guard logbook entry - 05-05-2024 - Reason: GREEN 1 should log to both Site and Control Room logbooks.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Remove the Notification Row */
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                            }

                        }
                        else if (colorId == 5)
                        {

                            var DuressEnabledUpdate = _context.ClientSiteDuress.Where(z => z.ClientSiteId == clientSiteRadioCheck.ClientSiteId);
                            //DuressEnabledUpdate.IsEnabled = false;
                            _context.ClientSiteDuress.RemoveRange(DuressEnabledUpdate);
                            /* remove Duressbutton Status from RadioCheckPushMessages*/
                            UpdateDuressButtonAcknowledged(clientSiteRadioCheck.ClientSiteId);


                            var guardLoginId = _context.GuardLogins
                            .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                            if (guardLoginId != null)
                            {
                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    GuardLoginId = guardLoginId.Id,
                                    EventDateTime = DateTime.Now,
                                    //Notes = "Duress Alarm De-Activated by Control Room",
                                    Notes = clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true


                                };
                                SaveGuardLog(guardLog);
                                if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                {
                                    var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                    if (guardLoginToUpdate != null)
                                    {
                                        guardLoginToUpdate.OffDuty = DateTime.Now;
                                        _context.SaveChanges();
                                    }
                                }

                            }
                            else
                            {
                                var latestRecord = _context.GuardLogins
                                .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                .OrderByDescending(r => r.Id)
                                 .FirstOrDefault();
                                if (latestRecord != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = latestRecord.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Duress Alarm De-Activated by Control Room",
                                        Notes = clientSiteRadioCheck.Status,
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);


                                }

                            }

                            /* linked duress De-Activated Start */
                            var ifSiteisLinkedDuressSite = checkIfASiteisLinkedDuress(clientSiteRadioCheck.ClientSiteId);
                            if (ifSiteisLinkedDuressSite.Count != 0)
                            {   /*get all linked duress sites */
                                var allLinkedSites = getallClientSitesLinkedDuress(clientSiteRadioCheck.ClientSiteId);
                                if (allLinkedSites.Count != 0)
                                {

                                    foreach (var linkedSite in allLinkedSites)
                                    {
                                        /* avoid Repete entery for duress enabled site */
                                        if (linkedSite.ClientSiteId != clientSiteRadioCheck.ClientSiteId)
                                        {

                                            LogBookEntryFromRcControlRoomMessages(0, clientSiteRadioCheck.GuardId, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, linkedSite.ClientSiteId, tmzdata);

                                            var DuressEnabledUpdateLinked = _context.ClientSiteDuress.Where(z => z.ClientSiteId == linkedSite.ClientSiteId && z.LinkedDuressParentSiteId == clientSiteRadioCheck.ClientSiteId && z.IsLinkedDuressParentSite == 0);
                                            //DuressEnabledUpdate.IsEnabled = false;
                                            _context.ClientSiteDuress.RemoveRange(DuressEnabledUpdateLinked);
                                            /* remove Duressbutton Status from RadioCheckPushMessages*/
                                            UpdateDuressButtonAcknowledged(linkedSite.ClientSiteId);
                                            var logBookIdLinked = GetClientSiteLogBookIdGloablmessage(linkedSite.ClientSiteId, LogBookType.DailyGuardLog, logbookdate);
                                            //var logBookIdLinked = GetClientSiteLogBookIdByLogBookMaxID(linkedSite.ClientSiteId, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                                            var logbookLinked = _context.ClientSiteLogBooks.SingleOrDefault(z => z.Id == logBookIdLinked);
                                            var guardLoginIdLinked = _context.GuardLogins
                            .FirstOrDefault(z => z.ClientSiteLogBookId == logBookIdLinked && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                            if (guardLoginId != null)
                                            {
                                                var guardLog = new GuardLog()
                                                {
                                                    ClientSiteLogBookId = logBookIdLinked,
                                                    GuardLoginId = guardLoginIdLinked.Id,
                                                    EventDateTime = DateTime.Now,
                                                    //Notes = "Duress Alarm De-Activated by Control Room",
                                                    Notes = clientSiteRadioCheck.Status,
                                                    IrEntryType = IrEntryType.Notification,
                                                    IsSystemEntry = true,
                                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                                    PlayNotificationSound = true


                                                };
                                                SaveGuardLog(guardLog);



                                            }
                                            else
                                            {

                                                var guardLog = new GuardLog()
                                                {
                                                    ClientSiteLogBookId = logBookIdLinked,
                                                    EventDateTime = DateTime.Now,
                                                    //Notes = "Duress Alarm De-Activated by Control Room",
                                                    Notes = clientSiteRadioCheck.Status,
                                                    IrEntryType = IrEntryType.Notification,
                                                    IsSystemEntry = true,
                                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                                    PlayNotificationSound = true

                                                };
                                                SaveGuardLog(guardLog);




                                            }

                                        }
                                    }

                                }

                            }

                            /* linked duress De-Activated end*/



                            _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                            _context.SaveChanges();

                        }
                        else if (colorId == 6)
                        {
                            /* New code for fixing the issue p4#129 */
                            var checkIfTypeOneManning = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                            if (checkIfTypeOneManning.Count == 0)
                            {


                                var guardLoginId = _context.GuardLogins
                              .FirstOrDefault(z => z.ClientSiteLogBookId == logBookId && z.GuardId == clientSiteRadioCheck.GuardId && z.OnDuty.Date == DateTime.Today);
                                var guardInitials = _context.Guards.Where(x => x.Id == clientSiteRadioCheck.GuardId).FirstOrDefault().Initial;
                                if (guardLoginId != null)
                                {
                                    var guardLog = new GuardLog()
                                    {
                                        ClientSiteLogBookId = logBookId,
                                        GuardLoginId = guardLoginId.Id,
                                        EventDateTime = DateTime.Now,
                                        //Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                        Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                        // Notes = "Guard Off Duty (Logbook Signout)",
                                        IrEntryType = IrEntryType.Notification,
                                        IsSystemEntry = true,
                                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                        PlayNotificationSound = true

                                    };
                                    SaveGuardLog(guardLog);
                                    if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                    {
                                        var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == guardLoginId.Id);
                                        if (guardLoginToUpdate != null)
                                        {
                                            guardLoginToUpdate.OffDuty = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }

                                }
                                else
                                {
                                    var latestRecord = _context.GuardLogins
                                    .Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId)
                                    .OrderByDescending(r => r.Id)
                                     .FirstOrDefault();
                                    if (latestRecord != null)
                                    {
                                        var guardLog = new GuardLog()
                                        {
                                            ClientSiteLogBookId = logBookId,
                                            GuardLoginId = latestRecord.Id,
                                            EventDateTime = DateTime.Now,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            // Notes = "Control Room tried to contact Guard[" + guardInitials + "] and they are on their way but running late.",
                                            Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                            // Notes = "Guard Off Duty (Logbook Signout)",
                                            IrEntryType = IrEntryType.Notification,
                                            IsSystemEntry = true,
                                            EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                            EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                            EventDateTimeZone = tmzdata.EventDateTimeZone,
                                            EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                            EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                            PlayNotificationSound = true

                                        };
                                        SaveGuardLog(guardLog);
                                        if (clientSiteRadioCheck.Status.Contains("Off Duty"))
                                        {
                                            var guardLoginToUpdate = _context.GuardLogins.SingleOrDefault(x => x.Id == latestRecord.Id);
                                            if (guardLoginToUpdate != null)
                                            {
                                                guardLoginToUpdate.OffDuty = DateTime.Now;
                                                _context.SaveChanges();
                                            }
                                        }

                                    }

                                }
                                _context.ClientSiteRadioChecks.RemoveRange(clientSiteRcStatus);
                                _context.SaveChanges();
                                var latestRadioChecksActivityRecord = _context.ClientSiteRadioChecksActivityStatus
                                 .Where(x => x.ClientSiteId == clientSiteRadioCheck.ClientSiteId
                                          && x.GuardId == clientSiteRadioCheck.GuardId
                                         ).ToList();



                                if (latestRadioChecksActivityRecord != null)
                                {
                                    _context.ClientSiteRadioChecksActivityStatus.RemoveRange(latestRadioChecksActivityRecord);
                                }

                            }
                            else
                            {
                                // Modify: No Guard logbook entry - 05-05-2024 - Reason: RED 4 should log to both Site and Control Room logbooks.
                                _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                                _context.SaveChanges();

                                var guardLog = new GuardLog()
                                {
                                    ClientSiteLogBookId = logBookId,
                                    EventDateTime = DateTime.Now,
                                    Notes = "Control Room Alert:" + clientSiteRadioCheck.Status,
                                    IrEntryType = IrEntryType.Notification,
                                    IsSystemEntry = true,
                                    EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                                    EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                                    EventDateTimeZone = tmzdata.EventDateTimeZone,
                                    EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                                    EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                                    PlayNotificationSound = true
                                };
                                SaveGuardLog(guardLog);
                                LogBookEntryFromRcControlRoomMessages(controlroomGuardLoginId, 0, null, clientSiteRadioCheck.Status, IrEntryType.Notification, 2, clientSiteRadioCheck.ClientSiteId, tmzdata);

                                /* Remove the Notification Row */
                                var removeList = GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == clientSiteRadioCheck.GuardId && x.ClientSiteId == clientSiteRadioCheck.ClientSiteId && x.GuardLoginTime != null && x.NotificationType == 1).ToList();
                                _context.ClientSiteRadioChecksActivityStatus.RemoveRange(removeList);
                                _context.SaveChanges();
                            }





                        }
                        else
                        {
                            _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                            _context.SaveChanges();


                        }

                    }
                    else
                    {

                        _context.ClientSiteRadioChecks.Add(clientSiteRadioCheck);
                        _context.SaveChanges();
                    }

                }
            }
            catch (Exception ex)
            {


            }
        }
        //for active guards-end


        public List<RadioCheckListGuardLoginData> GetClientSiteRadiocheckStatus(int clientSiteId, int guardId)
        {





            var param1 = new SqlParameter();
            param1.ParameterName = "@ClientSiteId";
            param1.SqlDbType = SqlDbType.Int;
            param1.SqlValue = clientSiteId;

            var param2 = new SqlParameter();
            param2.ParameterName = "@GuardId";
            param2.SqlDbType = SqlDbType.Int;
            param2.SqlValue = guardId;


            var allvalues = _context.RadioCheckListGuardLoginData.FromSqlRaw($"EXEC sp_GetActiveGuardRadioCheckStatusForRC @ClientSiteId,@GuardId", param1, param2).ToList();

            return allvalues;
        }

        //for global push message-start
        public int GetClientSiteLogBookIdGloablmessage(int clientsiteId, LogBookType type, DateTime date)
        {
            var logBook = _context?.ClientSiteLogBooks
            .FirstOrDefault(z => z.ClientSiteId == clientsiteId && z.Type == type && z.Date == date);

            if (logBook != null && logBook.Id != null)
            {
                return logBook.Id;
            }
            else
            {
                // p6#73 timezone bug - Modified by binoy on 24-01-2024 Date = DateTime.Today changed to Date = date
                var newLogBook = new ClientSiteLogBook()
                {
                    ClientSiteId = clientsiteId,
                    Type = LogBookType.DailyGuardLog,
                    Date = date
                };

                if (newLogBook.Id == 0)
                {
                    _context.ClientSiteLogBooks.Add(newLogBook);
                }
                _context.SaveChanges();
                // Handle the case where no matching log book is found or logBook.Id is null
                return newLogBook.Id; ; // Return null or another suitable default value
            }
        }
        //To get the count of ClientType start
        public int GetClientTypeCount(int? typeId)
        {
            var result = GetClientSite(typeId);
            return result;
        }
        public int GetClientSite(int? typeId)
        {
            return _context.ClientSites.Where(x => x.TypeId == typeId).Select(x => x.Id).Count();
        }
        //To get the count of ClientType stop
        //code added for client site dropdown starts
        public List<ClientType> GetUserClientTypesHavingAccess(int? userId)
        {
            var clientTypes = GetClientTypes().Where(x => x.IsActive == true).ToList();
            if (userId == null)
                return clientTypes;

            var allUserAccess = GetUserClientSiteAccess(userId);
            var clientTypeIds = allUserAccess.Select(x => x.ClientSite.TypeId).Distinct().ToList();
            return clientTypes.Where(x => clientTypeIds.Contains(x.Id)).ToList();
        }
        public List<ClientType> GetClientTypes()
        {
            return _context.ClientTypes.OrderBy(x => x.Name).ToList();
        }
        public List<UserClientSiteAccess> GetUserClientSiteAccess(int? userId)
        {
            return _context.UserClientSiteAccess
                .Where(x => (!userId.HasValue || userId.HasValue && x.UserId == userId) && x.ClientSite.IsActive == true)
                .Include(x => x.ClientSite)
                .Include(x => x.ClientSite.ClientType)
                .Include(x => x.User)
                .ToList();
        }
        public List<ClientSite> GetUserClientSitesHavingAccess(int? typeId, int? userId, string searchTerm)
        {
            var results = new List<ClientSite>();
            var clientSites = GetClientSites(typeId);
            if (userId == null)
                results = clientSites;
            else
            {
                var allUserAccess = GetUserClientSiteAccess(userId);
                var clientSiteIds = allUserAccess.Select(x => x.ClientSite.Id).Distinct().ToList();
                results = clientSites.Where(x => clientSiteIds.Contains(x.Id)).ToList();
            }

            if (!string.IsNullOrEmpty(searchTerm))
                results = results.Where(x => x.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(x.Address) && x.Address.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))).ToList();

            return results;
        }
        public List<ClientSite> GetUserClientSitesHavingAccessRadio(int? typeId, int? userId, string searchTerm)
        {
            var results = new List<ClientSite>();
            var clientSites = GetClientSitesRadio(typeId);
            if (userId == null)
                results = clientSites;
            else
            {
                var allUserAccess = GetUserClientSiteAccess(userId);
                var clientSiteIds = allUserAccess.Select(x => x.ClientSite.Id).Distinct().ToList();
                results = clientSites.Where(x => clientSiteIds.Contains(x.Id)).ToList();
            }

            if (!string.IsNullOrEmpty(searchTerm))
                results = results.Where(x => x.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(x.Address) && x.Address.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))).ToList();


            return results;
        }
        public List<ClientSite> GetClientSitesRadio(int? typeId)
        {
            return _context.ClientSites
                .Where(x => (!typeId.HasValue || (typeId.HasValue && x.TypeId == typeId.Value)) && x.IsActive == true)
                .Include(x => x.ClientType)
                .OrderBy(x => x.ClientType.Name)
                .ThenBy(x => x.Name)
                .ToList();
        }
        public List<State> GetStates()
        {
            /*
            Note: 
            1. If an new state is added then this needs to be manually added in table HrSettingsClientStates for all hrid which  has IsAllStateEnabled
               in the table HrSettings             
            2. Check if these needs to be added in ConfigDataProvider.GetStates() method
            */
            return new List<State>()
            {
                new State() { Name = "ACT" },
                new State() { Name = "NSW" },
                new State() { Name = "NT" },
                new State() { Name = "QLD" },
                new State() { Name = "SA" },
                new State() { Name = "TAS" },
                new State() { Name = "VIC" },
                new State() { Name = "WA" }
            }
            .OrderBy(x => x.Name)
            .ToList();
        }
        public List<ClientSite> GetClientSitesForState(string State)
        {
            return _context.ClientSites
                .Where(site => site.State == State)
                        .ToList();

        }
        public List<ClientSite> GetAllClientSites()
        {
            return _context.ClientSites.ToList();

        }
        public List<SelectListItem> GetUserClientSitesWithId(string types)
        {
            if (string.IsNullOrEmpty(types))
                return Enumerable.Empty<SelectListItem>().ToList();

            return GetAllClientSites()
                .Where(z => types.Split(';').Contains(z.ClientType.Name))
                .Select(z => new SelectListItem(z.Name, z.Id.ToString()))
                .ToList();
        }


        public List<KeyVehicleLog> GetKeyVehicleLogs(string truckno)
        {
            var results = _context.KeyVehicleLogs.Where(z => z.VehicleRego == truckno);


            return results.ToList();
        }

        public void LogBookEntryForRcControlRoomMessages(int loginGuardId, int selectedGuardId, string subject, string notifications,
                                                         IrEntryType entryType, int type, int clientSiteId, GuardLog tmzdata)
        {

            var guardInitials = string.Empty;
            var alreadyExistingSite = _context.RadioCheckLogbookSiteDetails.ToList();
            var clientSiteForLogbook = _context.ClientSites.Where(x => x.Id == alreadyExistingSite.FirstOrDefault().ClientSiteId)
                .Include(x => x.ClientType).OrderBy(x => x.ClientType.Name).ThenBy(x => x.Name).ToList();
            if (selectedGuardId != 0)
            {

                guardInitials = _context.Guards.Where(x => x.Id == selectedGuardId).FirstOrDefault().Name + " [" + _context.Guards.Where(x => x.Id == selectedGuardId).FirstOrDefault().Initial + "]";

            }
            /* Rc Status update*/
            if (type == 2)
            {
                if (clientSiteForLogbook.Count() > 0)
                {

                    var clientsitename = GetClientSites(clientSiteId).FirstOrDefault().Name;
                    notifications = "Control Room Alert for " + guardInitials + " - " + clientsitename + ": " + notifications;
                }


            }

            if (clientSiteForLogbook.Count != 0)
            {
                // p6#73 timezone bug - Modified by binoy 24-01-2024 changed DateTime.Today to localDateTime.Date
                var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)tmzdata.EventDateTimeUtcOffsetMinute);
                var logBookId = GetClientSiteLogBookIdGloablmessage(clientSiteForLogbook.FirstOrDefault().Id, LogBookType.DailyGuardLog, localDateTime.Date);

                if (loginGuardId != 0)
                {
                    var guardLoginId = GetGuardLoginId(Convert.ToInt32(loginGuardId), localDateTime.Date); // DateTime.Today
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        GuardLoginId = guardLoginId,
                        EventDateTime = DateTime.Now,
                        Notes = string.IsNullOrEmpty(subject) ? notifications : subject + " : " + notifications,
                        IrEntryType = entryType,
                        IsSystemEntry = true,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = true // Task p6#73_TimeZone issue -- added by Binoy - End

                    };
                    SaveGuardLog(guardLog);
                }
                else
                {
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        EventDateTime = DateTime.Now,
                        Notes = string.IsNullOrEmpty(subject) ? notifications : subject + " : " + notifications,
                        IrEntryType = entryType,
                        IsSystemEntry = true,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = true // Task p6#73_TimeZone issue -- added by Binoy - End
                    };
                    if (guardLog.ClientSiteLogBookId != 0)
                    {
                        SaveGuardLog(guardLog);
                    }

                }

            }

        }

        public void LogBookEntryFromRcControlRoomMessagesActionList(int loginGuardId, int selectedGuardId, string subject, string notifications,
                                                         IrEntryType entryType, int type, int clientSiteId, GuardLog tmzdata, string clientSiteNameActionList)
        {
            // Clean up visual prefix if present (e.g. [🔴 1] Status Name -> Status Name) - 05-05-2024
            if (!string.IsNullOrEmpty(notifications) && notifications.StartsWith("[") && notifications.Contains("]"))
            {
                notifications = notifications.Substring(notifications.IndexOf("]") + 1).Trim();
            }

            var guardInitials = string.Empty;
            var alreadyExistingSite = _context.RadioCheckLogbookSiteDetails.ToList();
            var clientSiteForLogbook = _context.ClientSites.Where(x => x.Id == alreadyExistingSite.FirstOrDefault().ClientSiteId)
                .Include(x => x.ClientType).OrderBy(x => x.ClientType.Name).ThenBy(x => x.Name).ToList();


            if (selectedGuardId != 0)
            {

                guardInitials = _context.Guards.Where(x => x.Id == selectedGuardId).FirstOrDefault().Name + " [" + _context.Guards.Where(x => x.Id == selectedGuardId).FirstOrDefault().Initial + "]";

            }
            /* Rc Status update*/
            if (type == 2)
            {
                if (clientSiteForLogbook.Count() > 0)
                {

                    var clientsitename = GetClientSites(clientSiteId).FirstOrDefault().Name;
                    if (guardInitials != string.Empty)
                    {
                        notifications = "Control Room Alert for " + guardInitials + " - " + clientsitename + ": " + notifications;

                    }
                    else
                    {

                        notifications = "Control Room Alert for " + clientsitename + ": " + notifications;
                    }
                }


            }

            if (clientSiteForLogbook.Count != 0)
            {

                var localDateTime = DateTime.Today;
                var entryTime = DateTime.Now;
                // p6#73 timezone bug - Modified by binoy 29-01-2024 changed DateTime.Today to localDateTime.Date
                // var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)tmzdata.EventDateTimeUtcOffsetMinute);
                var logBookId = GetClientSiteLogBookIdGloablmessage(clientSiteForLogbook.FirstOrDefault().Id, LogBookType.DailyGuardLog, localDateTime.Date);
                //var logbookdate = DateTime.Today;
                //var logbooktype = LogBookType.DailyGuardLog;      
                //var logBookId = GetClientSiteLogBookIdByLogBookMaxID(clientSiteForLogbook.FirstOrDefault().Id, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                //var entryTime = DateTimeHelper.GetLogbookEndTimeFromDate(logbookdate);
                var ClientSiteName = clientSiteForLogbook.Select(x => x.Name).FirstOrDefault();
                var ControlRoomMessage = "CRO STEPS message to " + clientSiteNameActionList + ":";
                if (loginGuardId != 0)
                {
                    var guardLoginId = GetGuardLoginId(Convert.ToInt32(loginGuardId), localDateTime.Date); // DateTime.Today
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        GuardLoginId = guardLoginId,
                        EventDateTime = DateTime.Now,
                        Notes = string.IsNullOrEmpty(subject) ? notifications : subject + " : " + ControlRoomMessage + " <br/> " + notifications,
                        IrEntryType = entryType,
                        IsSystemEntry = true,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = true // Task p6#73_TimeZone issue -- added by Binoy - End

                    };
                    SaveGuardLog(guardLog);
                }
                else
                {
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        EventDateTime = DateTime.Now,
                        Notes = string.IsNullOrEmpty(subject) ? notifications : subject + " : " + ControlRoomMessage + " <br/> " + notifications,
                        IrEntryType = entryType,
                        IsSystemEntry = true,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = true // Task p6#73_TimeZone issue -- added by Binoy - End
                    };
                    if (guardLog.ClientSiteLogBookId != 0)
                    {
                        SaveGuardLog(guardLog);
                    }

                }

            }

        }
        public void LogBookEntryFromRcControlRoomMessages(int loginGuardId, int selectedGuardId, string subject, string notifications,
                                                         IrEntryType entryType, int type, int clientSiteId, GuardLog tmzdata)
        {
            // Clean up visual prefix if present (e.g. [🔴 1] Status Name -> Status Name) - 05-05-2024
            if (!string.IsNullOrEmpty(notifications) && notifications.StartsWith("[") && notifications.Contains("]"))
            {
                notifications = notifications.Substring(notifications.IndexOf("]") + 1).Trim();
            }

            var guardInitials = string.Empty;
            var alreadyExistingSite = _context.RadioCheckLogbookSiteDetails.ToList();
            var clientSiteForLogbook = _context.ClientSites.Where(x => x.Id == alreadyExistingSite.FirstOrDefault().ClientSiteId)
                .Include(x => x.ClientType).OrderBy(x => x.ClientType.Name).ThenBy(x => x.Name).ToList();
            if (selectedGuardId != 0)
            {

                guardInitials = _context.Guards.Where(x => x.Id == selectedGuardId).FirstOrDefault().Name + " [" + _context.Guards.Where(x => x.Id == selectedGuardId).FirstOrDefault().Initial + "]";

            }
            /* Rc Status update*/
            if (type == 2 || type == 32)
            {
                if (clientSiteForLogbook.Count() > 0)
                {

                    var clientsitename = GetClientSites(clientSiteId).FirstOrDefault().Name;
                    if (guardInitials != string.Empty)
                    {
                        notifications = "Control Room Alert for " + guardInitials + " - " + clientsitename + ": " + notifications;

                    }
                    else
                    {

                        notifications = "Control Room Alert for " + clientsitename + ": " + notifications;
                    }
                }


            }

            if (clientSiteForLogbook.Count != 0)
            {
                var localDateTime = DateTime.Today;
                var entryTime = DateTime.Now;
                // p6#73 timezone bug - Modified by binoy 29-01-2024 changed DateTime.Today to localDateTime.Date
                // var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)tmzdata.EventDateTimeUtcOffsetMinute);
                var logBookId = GetClientSiteLogBookIdGloablmessage(clientSiteForLogbook.FirstOrDefault().Id, LogBookType.DailyGuardLog, localDateTime.Date);
                //var logbookdate = DateTime.Today;
                //var logbooktype = LogBookType.DailyGuardLog;      
                //var logBookId = GetClientSiteLogBookIdByLogBookMaxID(clientSiteForLogbook.FirstOrDefault().Id, logbooktype, out logbookdate); // Get Last Logbookid and logbook Date by latest logbookid  of the client site
                //var entryTime = DateTimeHelper.GetLogbookEndTimeFromDate(logbookdate);

                if (loginGuardId != 0)
                {
                    var guardLoginId = GetGuardLoginId(Convert.ToInt32(loginGuardId), localDateTime.Date); // DateTime.Today
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        GuardLoginId = guardLoginId,
                        EventDateTime = DateTime.Now,
                        Notes = string.IsNullOrEmpty(subject) ? notifications : subject + " : " + notifications,
                        IrEntryType = entryType,
                        IsSystemEntry = true,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = true // Task p6#73_TimeZone issue -- added by Binoy - End

                    };
                    SaveGuardLog(guardLog);
                }
                else
                {
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        EventDateTime = DateTime.Now,
                        Notes = string.IsNullOrEmpty(subject) ? notifications : subject + " : " + notifications,
                        IrEntryType = entryType,
                        IsSystemEntry = true,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy - Start
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = true // Task p6#73_TimeZone issue -- added by Binoy - End
                    };
                    if (guardLog.ClientSiteLogBookId != 0)
                    {
                        SaveGuardLog(guardLog);
                    }

                }

            }

        }

        //do's and donts-start
        public List<DosAndDontsField> GetDosandDontsFields(int type)
        {
            return _context.DosAndDontsField
                .Where(x => x.TypeId == type)
                .OrderBy(x => Convert.ToInt32(x.ReferenceNo))
                .ToList();
        }
        public int GetDosandDontsFieldsCount(int type)
        {
            return _context.DosAndDontsField.Where(x => x.TypeId == type).Count();
        }
        public void SaveDosandDontsField(DosAndDontsField dosanddontsField)
        {
            if (dosanddontsField.Id == -1)
            {
                dosanddontsField.Id = 0;
                _context.DosAndDontsField.Add(dosanddontsField);
            }
            else
            {
                var dosanddontsFieldUpdate = _context.DosAndDontsField.SingleOrDefault(x => x.Id == dosanddontsField.Id);
                if (dosanddontsFieldUpdate != null)
                {
                    dosanddontsFieldUpdate.Name = dosanddontsField.Name;
                    dosanddontsFieldUpdate.TypeId = dosanddontsField.TypeId;
                    dosanddontsFieldUpdate.ReferenceNo = dosanddontsField.ReferenceNo;
                }
            }
            _context.SaveChanges();
        }
        public void DeleteDosandDontsField(int id)
        {
            var DosAndDontsFieldToDelete = _context.DosAndDontsField.SingleOrDefault(x => x.Id == id);
            if (DosAndDontsFieldToDelete == null)
                throw new InvalidOperationException();

            _context.Remove(DosAndDontsFieldToDelete);
            _context.SaveChanges();
        }
        //code to get ActionList start
        public RCActionList GetActionlist(int Cliensiteid)
        {
            var ActionList = _context?.RCActionList
            .FirstOrDefault(z => z.ClientSiteID == Cliensiteid);
            return ActionList;
        }
        public string GetUserClientSites(string searchTerm)
        {
            var clientSites = _context?.ClientSites
     .Where(z => string.IsNullOrEmpty(searchTerm) || z.Name.ToLower().Contains(searchTerm.ToLower()))
     .FirstOrDefault();

            if (clientSites != null)
            {
                return clientSites.Address;
            }
            else
            {
                // Handle the case when no matching record is found
                return "No matching record found";
            }
        }
        public int GetUserClientSitesRCList(string searchTerm)
        {
            var clientSites = _context?.ClientSites
     .Where(z => string.IsNullOrEmpty(searchTerm) || z.Name.ToLower().Contains(searchTerm.ToLower()))
     .FirstOrDefault();

            if (clientSites != null)
            {
                return clientSites.Id;
            }
            else
            {
                // Handle the case when no matching record is found
                return 0;
            }
        }
        //code to get ActionList stop

        //To Delete RadiocheckStatusKV
        public void DeleteClientSiteRadioCheckActivityStatusForKV(int id)
        {
            var clientSiteRadioCheckActivityStatusToDelete = _context.ClientSiteRadioChecksActivityStatus.Where(x => x.Id == id);
            if (clientSiteRadioCheckActivityStatusToDelete == null)
                throw new InvalidOperationException();
            foreach (var item in clientSiteRadioCheckActivityStatusToDelete)
            {
                _context.Remove(item);
            }


            _context.SaveChanges();
        }

        //do's and donts-end
        //KPI Telematics-start
        public List<KPITelematicsField> GetKPITelemarics(int type)
        {
            return _context.KPITelematicsField
                 .Where(x => x.TypeId == type).OrderBy(x => x.Name)
                .ToList();
        }

        public void SaveKPITelematics(KPITelematicsField kpitelematics)
        {
            if (kpitelematics.Id == -1)
            {
                kpitelematics.Id = 0;
                _context.KPITelematicsField.Add(kpitelematics);
            }
            else
            {
                var KpiTelematicsUpdate = _context.KPITelematicsField.SingleOrDefault(x => x.Id == kpitelematics.Id);
                if (KpiTelematicsUpdate != null)
                {
                    KpiTelematicsUpdate.Name = kpitelematics.Name;

                    KpiTelematicsUpdate.Mobile = kpitelematics.Mobile;
                    KpiTelematicsUpdate.Email = kpitelematics.Email;
                    KpiTelematicsUpdate.TypeId = kpitelematics.TypeId;
                }
            }
            _context.SaveChanges();
        }
        public void DeleteKPITelematics(int id)
        {
            var KPITelematicsToDelete = _context.KPITelematicsField.SingleOrDefault(x => x.Id == id);
            if (KPITelematicsToDelete == null)
                throw new InvalidOperationException();
            //p2-171--equipmts-start
            if (KPITelematicsToDelete.TypeId == 2)// to check whether this is an equipment type
            {
                var siteEquipmentDetails = _context.SiteEquipmentsDetails.Where(x => x.EquipmentId == id && x.IsDeleted == false).ToList(); // get all the equipments under this euipment typ and delete it  
                if (siteEquipmentDetails.Count() > 0)
                {
                    foreach (var item in siteEquipmentDetails)
                    {
                        _clientSiteWandDataProvider.DeleteClientSiteEquipments(item.Id);
                    }
                }
            }
            //p2-171--equipmts-end
            _context.Remove(KPITelematicsToDelete);
            _context.SaveChanges();
        }
        //KPI Telematics End
        public void SaveDuressApp(DuressAppField duressapp)
        {
            if (duressapp.Id == -1)
            {
                duressapp.Id = 0;
                _context.DuressAppField.Add(duressapp);
            }
            else
            {
                var duressappUpdate = _context.DuressAppField.SingleOrDefault(x => x.Id == duressapp.Id);
                if (duressappUpdate != null)
                {
                    duressappUpdate.Name = duressapp.Name;

                    duressappUpdate.Label = duressapp.Label;

                    duressappUpdate.TypeId = duressapp.TypeId;

                    duressappUpdate.ProfileId = duressapp.ProfileId;
                }
            }
            _context.SaveChanges();
        }
        public void DeleteDuressApp(int id)
        {
            var DuressAppToDelete = _context.DuressAppField.SingleOrDefault(x => x.Id == id);
            if (DuressAppToDelete == null)
                throw new InvalidOperationException();

            _context.Remove(DuressAppToDelete);
            _context.SaveChanges();
        }
        public int SavePushMessage(RadioCheckPushMessages radioCheckPushMessages)
        {
            _context.RadioCheckPushMessages.Add(radioCheckPushMessages);
            _context.SaveChanges();
            return radioCheckPushMessages.Id;
        }

        public void UpdateIsAcknowledged(int rcPushMessageId)
        {
            var radioCheckPushMessages = _context.RadioCheckPushMessages.SingleOrDefault(x => x.Id == rcPushMessageId);
            if (radioCheckPushMessages == null)
                throw new InvalidOperationException();
            radioCheckPushMessages.IsAcknowledged = 1;
            radioCheckPushMessages.PlayNotificationSound = true; // Project 4 , Task 48, Audio notification, Added By Binoy
            _context.SaveChanges();

        }

        public void UpdateDuressButtonAcknowledged(int ClientSiteId)
        {
            var duressButtonList = _context.RadioCheckPushMessages.Where(x => x.ClientSiteId == ClientSiteId && x.IsDuress == 1 && x.IsAcknowledged == 0).ToList();
            if (duressButtonList == null)
                throw new InvalidOperationException();
            foreach (var row in duressButtonList)
            {
                row.IsAcknowledged = 1;
                _context.SaveChanges();

            }

        }
        public void CopyPreviousDaysPushMessageToLogBook(List<RadioCheckPushMessages> previousDayPushmessageList, int logBookId, int guardLoginId, GuardLog tmzdata)
        {
            foreach (var pushMessage in previousDayPushmessageList)
            {
                if (pushMessage.IsAcknowledged == 0)
                {
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        GuardLoginId = guardLoginId,
                        EventDateTime = DateTime.Now,
                        Notes = pushMessage.Notes,
                        IrEntryType = IrEntryType.Alarm,
                        RcPushMessageId = pushMessage.Id,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = false
                    };
                    SaveGuardLog(guardLog);

                }

            }

        }

        public void CopyPreviousDaysDuressToLogBook(List<RadioCheckPushMessages> previousDayDuressList, int logBookId, int guardLoginId, GuardLog tmzdata)
        {
            foreach (var pushMessage in previousDayDuressList)
            {
                if (pushMessage.IsAcknowledged == 0)
                {
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        IsSystemEntry = true,
                        GuardLoginId = guardLoginId,
                        EventDateTime = DateTime.Now,
                        Notes = pushMessage.Notes,
                        IrEntryType = IrEntryType.Alarm,
                        RcPushMessageId = pushMessage.Id,
                        EventDateTimeLocal = tmzdata.EventDateTimeLocal,
                        EventDateTimeLocalWithOffset = tmzdata.EventDateTimeLocalWithOffset,
                        EventDateTimeZone = tmzdata.EventDateTimeZone,
                        EventDateTimeZoneShort = tmzdata.EventDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = tmzdata.EventDateTimeUtcOffsetMinute,
                        PlayNotificationSound = false
                    };
                    SaveGuardLog(guardLog);

                }

            }

        }
        public List<KeyVehicleLogProfile> GetKeyVehicleLogVisitorProfile()
        {
            return _context.KeyVehicleLogVisitorProfiles.ToList();
        }
        public List<KeyVehicleLog> GetKeyVehicleLogsByID(int Id)
        {
            var results = _context.KeyVehicleLogs.Where(z => z.Id == Id);


            return results.ToList();
        }

        public void UpdateDuressAlarmPlayedStatus()
        {
            var alarmplayed = _context.ClientSiteDuress.Where(x => x.IsEnabled == true && x.PlayDuressAlarm == true);

            foreach (var a in alarmplayed)
            {
                a.PlayDuressAlarm = false;
            }
            _context.SaveChanges();

        }
        public List<KeyVehicleLogVisitorPersonalDetail> GetKeyVehicleLogVisitorPersonalDetailsWithPersonName(string personName)
        {
            return _context.KeyVehicleLogVisitorPersonalDetails
                .Include(z => z.KeyVehicleLogProfile)
                .Where(z => string.IsNullOrEmpty(personName) || string.Equals(z.PersonName, personName))
                .ToList();
        }
        public List<KeyVehicleLog> GetKeyVehicleLogsWithKeyNo(string KeyNo)
        {
            var results = _context.KeyVehicleLogs.Where(z => z.KeyNo.Contains(KeyNo));

            //results.Include(x => x.ClientSiteLogBook)
            //    .Include(x => x.GuardLogin)
            //    .Include(x => x.ClientSiteLocation)
            //    .Include(x => x.ClientSitePoc)
            //    .Load();

            return results.OrderByDescending(z => z.Id).ToList();
        }
        public List<KeyVehicleLogAuditHistory> GetAuditHistoryWithKeyVehicleLogId(int id)
        {
            return _context.KeyVehicleLogAuditHistory
                .Where(z => z.KeyVehicleLogId == id)
                .Include(z => z.GuardLogin)
                .ThenInclude(z => z.Guard)
                .ToList();
        }
        //To get the Details of RadiocheckLogbookDetails start
        public RadioCheckLogbookSiteDetails GetRadiocheckLogbookDetails()
        {
            // Use FirstOrDefault instead of SingleOrDefault to prevent "Sequence contains more than one element"
            // if multiple configuration records exist.
            return _context.RadioCheckLogbookSiteDetails.OrderByDescending(x => x.Id).FirstOrDefault();
        }

        //To get the Details of RadiocheckLogbookDetails stop

        public int GetClientTypeByClientSiteId(int ClientSiteId)
        {
            var typeid = _context.ClientSites.Where(x => x.Id == ClientSiteId).FirstOrDefault().TypeId;
            return typeid;
        }

        //p1-191 hr files task 3-start
        //public void SaveHRSettings(HrSettings hrSettings, int[] selctedSites, string[] selectedStates)
        //{



        //    if (hrSettings.Id == 0)
        //    {
        //        _context.HrSettings.Add(hrSettings);
        //        _context.SaveChanges();
        //        int newId = hrSettings.Id;
        //        if (newId != 0)
        //        {
        //            // Sites 

        //            foreach (var siteId in selctedSites)
        //            {
        //                HrSettingsClientSites HrSettingsClientSites = new HrSettingsClientSites()
        //                {

        //                    ClientSiteId = siteId,
        //                    HrSettingsId = newId

        //                };


        //                _context.HrSettingsClientSites.Add(HrSettingsClientSites);
        //                _context.SaveChanges();

        //            }


        //            // State
        //            if (selectedStates.Count() != 0)
        //            {
        //                foreach (var state in selectedStates)
        //                {
        //                    HrSettingsClientStates HrSettingsStates = new HrSettingsClientStates()
        //                    {


        //                        HrSettingsId = newId,
        //                        State = state

        //                    };


        //                    _context.HrSettingsClientStates.Add(HrSettingsStates);
        //                    _context.SaveChanges();

        //                }

        //            }


        //        }
        //    }
        //    else
        //    {
        //        var hrSettingsToUpdate = _context.HrSettings.SingleOrDefault(x => x.Id == hrSettings.Id);
        //        if (hrSettingsToUpdate != null)
        //        {
        //            hrSettingsToUpdate.HRGroupId = hrSettings.HRGroupId;
        //            hrSettingsToUpdate.ReferenceNoAlphabetId = hrSettings.ReferenceNoAlphabetId;
        //            hrSettingsToUpdate.ReferenceNoNumberId = hrSettings.ReferenceNoNumberId;
        //            hrSettingsToUpdate.Description = hrSettings.Description;
        //            _context.SaveChanges();
        //        }

        //        var hrremoveSites = _context.HrSettingsClientSites.Where(x => x.HrSettingsId == hrSettings.Id).ToList();
        //        if (hrremoveSites != null)
        //        {
        //            _context.HrSettingsClientSites.RemoveRange(hrremoveSites);
        //            _context.SaveChanges();

        //        }
        //        foreach (var siteId in selctedSites)
        //        {
        //            HrSettingsClientSites HrSettingsClientSites = new HrSettingsClientSites()
        //            {

        //                ClientSiteId = siteId,
        //                HrSettingsId = hrSettings.Id

        //            };

        //            _context.HrSettingsClientSites.Add(HrSettingsClientSites);
        //            _context.SaveChanges();

        //        }





        //        var hrremoveStates = _context.HrSettingsClientStates.Where(x => x.HrSettingsId == hrSettings.Id).ToList();
        //        if (hrremoveStates != null)
        //        {
        //            _context.HrSettingsClientStates.RemoveRange(hrremoveStates);
        //            _context.SaveChanges();

        //        }
        //        foreach (var State in selectedStates)
        //        {
        //            HrSettingsClientStates HrSettingsStates = new HrSettingsClientStates()
        //            {

        //                State = State,
        //                HrSettingsId = hrSettings.Id

        //            };

        //            _context.HrSettingsClientStates.Add(HrSettingsStates);
        //            _context.SaveChanges();

        //        }





        //    }

        //}

        public void SaveHRSettings(HrSettings hrSettings, int[] selctedSites, string[] selectedStates)
        {
            // Normalize description (trim & lowercase)
            string desc = hrSettings.Description?.Trim().ToLower();

            if (string.IsNullOrEmpty(desc))
            {
                throw new ArgumentException("Description cannot be empty.");
            }

            // Check if description already exists
            // Check if active description already exists
            bool isDuplicate = _context.HrSettings
                .Any(x => x.Description.Trim().ToLower() == desc
                          && x.Id != hrSettings.Id
                          && x.IsDeleted == false); // check only active records

            if (isDuplicate)
            {
                throw new InvalidOperationException("Description already exists. Please choose a different one.");
            }

            if (hrSettings.Id == 0)
            {
                // Insert new HrSettings
                _context.HrSettings.Add(hrSettings);
                _context.SaveChanges();
                int newId = hrSettings.Id;

                if (newId != 0)
                {
                    // Add Sites
                    foreach (var siteId in selctedSites)
                    {
                        _context.HrSettingsClientSites.Add(new HrSettingsClientSites
                        {
                            ClientSiteId = siteId,
                            HrSettingsId = newId
                        });
                    }

                    // Add States
                    foreach (var state in selectedStates ?? Array.Empty<string>())
                    {
                        _context.HrSettingsClientStates.Add(new HrSettingsClientStates
                        {
                            HrSettingsId = newId,
                            State = state
                        });
                    }

                    _context.SaveChanges();
                }
            }
            else
            {
                // Update existing HrSettings
                var hrSettingsToUpdate = _context.HrSettings.SingleOrDefault(x => x.Id == hrSettings.Id);
                if (hrSettingsToUpdate != null)
                {
                    string oldDescription = hrSettingsToUpdate.Description?.ToLower().Trim();

                    hrSettingsToUpdate.HRGroupId = hrSettings.HRGroupId;
                    hrSettingsToUpdate.ReferenceNoAlphabetId = hrSettings.ReferenceNoAlphabetId;
                    hrSettingsToUpdate.ReferenceNoNumberId = hrSettings.ReferenceNoNumberId;
                    hrSettingsToUpdate.Description = hrSettings.Description;
                    hrSettingsToUpdate.DateType = hrSettings.DateType;
                    hrSettingsToUpdate.IsAllClientTypeEnabled = hrSettings.IsAllClientTypeEnabled;
                    hrSettingsToUpdate.IsAllStateEnabled = hrSettings.IsAllStateEnabled;

                    // Cascade description change to all linked guard compliance records natively in the DB
                    var refNumber = _context.ReferenceNoNumbers.FirstOrDefault(x => x.Id == hrSettings.ReferenceNoNumberId)?.Name ?? "";
                    var refAlphabet = _context.ReferenceNoAlphabets.FirstOrDefault(x => x.Id == hrSettings.ReferenceNoAlphabetId)?.Name ?? "";
                    string updatedDescription = string.IsNullOrEmpty(refNumber + refAlphabet) ? hrSettings.Description : (refNumber + refAlphabet + " " + hrSettings.Description);
                    
                    var linkedGuardRecords = _context.GuardComplianceLicense.Where(x => x.HrSettingsId == hrSettings.Id).ToList();
                    foreach (var rec in linkedGuardRecords)
                    {
                        rec.Description = updatedDescription;
                    }

                    // Cascade to legacy records without an ID that match the OLD description
                    if (!string.IsNullOrEmpty(oldDescription))
                    {
                        var legacyRecords = _context.GuardComplianceLicense
                            .Where(x => x.HrSettingsId == null)
                            .ToList()
                            .Where(x => !string.IsNullOrEmpty(x.Description) && 
                                        (x.Description.ToLower().Trim() == oldDescription || 
                                         x.Description.ToLower().Trim().EndsWith(" " + oldDescription)))
                            .ToList();
                            
                        foreach(var legacy in legacyRecords)
                        {
                            legacy.HrSettingsId = hrSettings.Id; // Fix the broken link permanently!
                            legacy.Description = updatedDescription;
                        }
                    }
                }

                // Remove old sites & states
                _context.HrSettingsClientSites.RemoveRange(
                    _context.HrSettingsClientSites.Where(x => x.HrSettingsId == hrSettings.Id)
                );
                _context.HrSettingsClientStates.RemoveRange(
                    _context.HrSettingsClientStates.Where(x => x.HrSettingsId == hrSettings.Id)
                );

                _context.SaveChanges();


                // Add new sites
                if (hrSettings.IsAllClientTypeEnabled)
                {
                    var sites = _context.ClientSites.Include(c => c.ClientType).Where(x => x.IsActive && x.ClientType.IsActive).Select(x => x.Id).ToList();
                    foreach (var siteId in sites)
                    {
                        _context.HrSettingsClientSites.Add(new HrSettingsClientSites
                        {
                            ClientSiteId = siteId,
                            HrSettingsId = hrSettings.Id
                        });
                    }
                }
                else
                {
                    foreach (var siteId in selctedSites)
                    {
                        _context.HrSettingsClientSites.Add(new HrSettingsClientSites
                        {
                            ClientSiteId = siteId,
                            HrSettingsId = hrSettings.Id
                        });
                    }
                }


                // Add new states
                if (hrSettings.IsAllStateEnabled)
                {
                    selectedStates = GetStates().Select(x => x.Name).ToArray();
                }
                foreach (var state in selectedStates ?? Array.Empty<string>())
                {
                    _context.HrSettingsClientStates.Add(new HrSettingsClientStates
                    {
                        HrSettingsId = hrSettings.Id,
                        State = state
                    });
                }
            }
            _context.SaveChanges();

        }

        public void DeleteHRSettings(int id)
        {
            var deleteHrSettings = _context.HrSettings.SingleOrDefault(x => x.Id == id);
            if (deleteHrSettings != null)
                //_context.HrSettings.Remove(deleteHrSettings);
                deleteHrSettings.IsDeleted = true;

            _context.SaveChanges();
        }

        public void UpdateHRLockSettings(int id, bool status)
        {
            var updateHRLockSettings = _context.HrSettings.SingleOrDefault(x => x.Id == id);
            if (updateHRLockSettings != null)
            {

                updateHRLockSettings.HRLock = status;
                _context.SaveChanges();
            }
        }
        public void UpdateHRBanSettings(int id, bool status)
        {
            var updateHRBanSettings = _context.HrSettings.SingleOrDefault(x => x.Id == id);
            if (updateHRBanSettings != null)
            {

                updateHRBanSettings.HRBanEdit = status;
                _context.SaveChanges();
            }
        }
        public void SaveLicensesTypes(LicenseTypes licenseTypes)
        {
            if (licenseTypes.Id == -1)
            {
                licenseTypes.Id = 0;
                _context.LicenseTypes.Add(licenseTypes);
            }
            else
            {
                var licenseTypesToUpdate = _context.LicenseTypes.SingleOrDefault(x => x.Id == licenseTypes.Id);
                if (licenseTypesToUpdate != null)
                {
                    licenseTypesToUpdate.Name = licenseTypes.Name;
                    licenseTypesToUpdate.IsDeleted = false;

                }
            }
            _context.SaveChanges();
        }
        public void DeleteLicensesTypes(int id)
        {
            var licenseTypeToDelete = _context.LicenseTypes.SingleOrDefault(x => x.Id == id);
            if (licenseTypeToDelete != null)
                licenseTypeToDelete.IsDeleted = true;
            _context.SaveChanges();
        }
        //p1-191 hr files task 3-end
        //P4-79 MENU CORRECTIONS START
        public List<GuardLogin> GetGuardLogs(int clientSiteId)
        {



            //return _context.GuardLogs
            //    .Where(z => z.ClientSiteLogBook.ClientSiteId == clientSiteId && z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog
            //            && z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate &&
            //            (!excludeSystemLogs || (excludeSystemLogs && (!z.IsSystemEntry || z.IrEntryType.HasValue))))
            //    .Include(z => z.GuardLogin.Guard)
            //    .OrderBy(z => z.EventDateTimeLocal.HasValue? z.EventDateTimeLocal : z.EventDateTime) // p6#73 timezone bug - Modified by binoy 29-01-2024
            //    .ThenBy(z => z.Id)
            //    //.OrderBy(z => z.Id)
            //    //.ThenBy(z => z.EventDateTime)
            //    .ToList();

            var data = _context.GuardLogins
               .Where(z => z.ClientSiteId == clientSiteId)
               .Include(z => z.Guard)
               .ToList();



            return data;
        }
        //P4-79 MENU CORRECTIONS END
        public Guard GetGuardsWtihProviderNumber(int guardId)
        {

            var guards = _context.Guards.Where(x => x.Id == guardId).FirstOrDefault();
            if (guards != null)
            {
                if (guards.Provider != null)
                {
                    var results = _context.KeyVehicleLogs.Where(x => x.CompanyName == guards.Provider).FirstOrDefault();
                    guards.ProviderNo = results != null ? results.CompanyLandline : string.Empty;
                }
                else
                {
                    guards.ProviderNo = string.Empty;

                }


            }



            return guards;
        }

        public List<RCLinkedDuressClientSites> checkIfASiteisLinkedDuress(int siteId)
        {

            var ifexist = _context.RCLinkedDuressClientSites
               .Where(z => z.ClientSiteId == siteId)
               .ToList();
            return ifexist;

        }

        public List<RCLinkedDuressClientSites> getallClientSitesLinkedDuress(int siteId)
        {
            var linkedSitesList = new List<RCLinkedDuressClientSites>();
            var ifexist = _context.RCLinkedDuressClientSites
               .Where(z => z.ClientSiteId == siteId)
               .ToList();
            if (ifexist.Count > 0)
            {
                var rclinkedId = ifexist.FirstOrDefault().RCLinkedId;
                var alllinkedSites = _context.RCLinkedDuressClientSites.Where(x => x.RCLinkedId == rclinkedId).ToList();
                linkedSitesList = alllinkedSites;
            }
            return linkedSitesList;
        }

        public List<RCLinkedDuressMaster> getallRCLinkedDuressMaster()
        {
            var linkedSitesList = _context.RCLinkedDuressMaster.ToList();
            return linkedSitesList;
        }


        public bool IsRClogbookStampRequired(string StampedByName)
        {
            bool Req = false;
            if (!string.IsNullOrEmpty(StampedByName))
            {
                var RecExists = _context.IncidentReportFields.Where(x => x.TypeId == ReportFieldType.NotifiedBy && x.Name.Equals(StampedByName)).FirstOrDefault();
                if (RecExists.StampRcLogbook == true)
                    Req = true;
            }
            return Req;
        }

        public List<FileDownloadAuditLogs> GetFileDownloadAuditLogsData(DateTime logFromDate, DateTime logToDate)
        {
            var r = _context.FileDownloadAuditLogs.Where(x => x.EventDateTime >= logFromDate.Date && x.EventDateTime < logToDate.Date.AddDays(1))
                .Include(u => u.User)
                .Include(g => g.Guard)
                .OrderByDescending(x => x.EventDateTime)  // Sort by latest EventDateTime
                .ToList();
            return r;
        }

        public void CreateDownloadFileAuditLogEntry(FileDownloadAuditLogs fdal)
        {
            if (fdal != null)
            {
                _context.Add(fdal);
                _context.SaveChanges();
            }
        }

        /* p1-373 a page that logs the download itself (eg Downloads with the guard licence no) has already written a row - don't add a second one */
        public bool HasRecentDownloadAuditLog(string fileName, string ipAddress, DateTime since)
        {
            return _context.FileDownloadAuditLogs
                .Any(x => x.EventDateTime >= since && x.IPAddress == ipAddress && x.DwnlFileName == fileName);
        }

        /* p1-373 category shown in the Download Logs report for a file under /StaffDocs, eg "Client (Site) SOP - <site>" */
        public string GetStaffDocumentAuditCategory(string fileName)
        {
            var doc = _context.StaffDocuments
                .Where(x => x.FileName == fileName)
                .OrderByDescending(x => x.LastUpdated)
                .Select(x => new { x.DocumentType, x.ClientSite, x.CategoryId })
                .FirstOrDefault();
            if (doc == null)
                return "Staff Document";

            var category = Enum.IsDefined(typeof(StaffDocumentType), doc.DocumentType)
                ? ((StaffDocumentType)doc.DocumentType).ToDisplayName()
                : "Staff Document";

            string detail = null;
            if (doc.ClientSite.HasValue)
                detail = _context.ClientSites.Where(x => x.Id == doc.ClientSite.Value).Select(x => x.Name).FirstOrDefault();
            else if (doc.CategoryId.HasValue)
                detail = _context.StaffDocumentCategories.Where(x => x.Id == doc.CategoryId.Value).Select(x => x.Name).FirstOrDefault();

            return string.IsNullOrEmpty(detail) ? category : $"{category} - {detail}";
        }


        public List<ClientSiteRadioChecksActivityStatus_History> GetGuardFusionLogs(int clientSiteId, DateTime logFromDate, DateTime logToDate, bool excludeSystemLogs)
        {
            //var data = _context.ClientSiteRadioChecksActivityStatus_History
            //.Where(z => z.ClientSiteId == clientSiteId )
            //.ToList();

            var data = _context.ClientSiteRadioChecksActivityStatus_History
               .AsNoTracking()
               .Where(z => z.ClientSiteId == clientSiteId && z.EventDateTime.Date >= logFromDate && z.EventDateTime.Date <= logToDate)
               .ToList();

            var checkGMT = data
                  .Where(x => !x.ActivityType.Trim().ToUpper().Equals("SW") && x.EventDateTimeZoneShort != null && (x.ActivityType.Trim().ToUpper().Equals("LB")) && (x.NotificationType != 1))
                  .Select(x => x.EventDateTimeZoneShort)
                  .FirstOrDefault();

            if (checkGMT != null)
            {
                data.ForEach(x =>
                {
                    if (x.EventDateTimeZoneShort == null)
                    {
                        x.EventDateTimeZoneShort = checkGMT;
                        x.EventDateTime = x.LastSWCreatedTime ?? x.EventDateTime;
                        x.EventDateTimeLocal = x.LastSWCreatedTime ?? x.EventDateTime;
                    }
                });

            }

            //notificationCreatedTime

            data.AddRange(GetLogbookIrsMissingFromFusion(new[] { clientSiteId }, logFromDate, logToDate));

            var returnData = data.OrderBy(z => z.EventDateTime)
            .ToList();

            // One scan can be stored more than once (same guard, tag, minute); show it once.
            return DuplicateRecordFilter.RemoveDuplicateFusionLogs(returnData);
        }

        public const string FusionUnknownGuardName = "Un known";

        /* Fusion reads only ClientSiteRadioChecksActivityStatus_History. The Insert_IncidentReports
           trigger skips an IR with no GuardId (web IRs raised by a site login without a guard), so
           such an IR never reaches Fusion even though its entry is in the site's logbook. This builds
           a Fusion row from that logbook entry, guard shown as "Un known".

           Only IRs missing from Fusion are added: an IR that has any history row (looked up by IRId,
           so whatever date the trigger stamped on it) is skipped, so nothing is shown twice. The
           entry is matched to its IR by file name (the logbook note is the IR file name without
           ".pdf") and added only to the IR's own site - the copy a position logbook entry puts in
           another site's logbook is left out, as the trigger would have. Rows are not saved; they
           exist only in the report. Ids are negative so they never clash with a history row id. */
        private List<ClientSiteRadioChecksActivityStatus_History> GetLogbookIrsMissingFromFusion(int[] clientSiteIds, DateTime logFromDate, DateTime logToDate)
        {
            var result = new List<ClientSiteRadioChecksActivityStatus_History>();
            if (clientSiteIds == null || clientSiteIds.Length == 0)
                return result;

            var fromDate = logFromDate.Date;
            var toDate = logToDate.Date;

            var irLogs = _context.GuardLogs
                .AsNoTracking()
                .Where(z => z.IsIRReportTypeEntry &&
                            clientSiteIds.Contains(z.ClientSiteLogBook.ClientSiteId) &&
                            z.ClientSiteLogBook.Date >= fromDate &&
                            z.ClientSiteLogBook.Date <= toDate &&
                            z.Notes != null && z.Notes != "")
                .Select(z => new
                {
                    z.Id,
                    z.ClientSiteLogBook.ClientSiteId,
                    z.Notes,
                    z.EventDateTime,
                    z.EventDateTimeLocal,
                    z.EventDateTimeLocalWithOffset,
                    z.EventDateTimeZone,
                    z.EventDateTimeZoneShort,
                    z.EventDateTimeUtcOffsetMinute,
                    z.IrEntryType,
                    z.GpsCoordinates
                })
                .ToList();

            if (irLogs.Count == 0)
                return result;

            static string IrFileName(string notes)
            {
                var name = notes.Trim();
                return name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? name : name + ".pdf";
            }

            var fileNames = irLogs.Select(x => IrFileName(x.Notes)).Distinct().ToList();
            var irByFileName = _context.IncidentReports
                .AsNoTracking()
                .Where(x => fileNames.Contains(x.FileName))
                .Select(x => new { x.Id, x.FileName, x.ClientSiteId })
                .ToList()
                .GroupBy(x => x.FileName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First(), StringComparer.OrdinalIgnoreCase);

            var irIds = irByFileName.Values.Select(x => x.Id).ToList();
            var irIdsInFusion = irIds.Count == 0
                ? new HashSet<int>()
                : _context.ClientSiteRadioChecksActivityStatus_History
                    .AsNoTracking()
                    .Where(h => h.IRId.HasValue && irIds.Contains(h.IRId.Value))
                    .Select(h => h.IRId.Value)
                    .Distinct()
                    .ToHashSet();

            var siteNames = _context.ClientSites
                .AsNoTracking()
                .Where(x => clientSiteIds.Contains(x.Id))
                .Select(x => new { x.Id, x.Name })
                .ToDictionary(x => x.Id, x => x.Name);

            foreach (var log in irLogs)
            {
                // No IR record for this entry: nothing to link to, and it cannot be confirmed missing.
                if (!irByFileName.TryGetValue(IrFileName(log.Notes), out var ir))
                    continue;

                // Already in Fusion, or the copy of an IR that belongs to another site.
                if (irIdsInFusion.Contains(ir.Id) || ir.ClientSiteId != log.ClientSiteId)
                    continue;

                // Same date/time handling as the LB rows: the logbook's site-local time.
                var eventTime = log.EventDateTimeLocal ?? log.EventDateTime;

                result.Add(new ClientSiteRadioChecksActivityStatus_History
                {
                    Id = -log.Id,
                    ClientSiteId = log.ClientSiteId,
                    SiteName = siteNames.TryGetValue(log.ClientSiteId, out var siteName) ? siteName : null,
                    GuardId = null,
                    GuardName = FusionUnknownGuardName,
                    ActivityType = "IR",
                    ActivityDescription = "Created",
                    IRId = ir.Id,
                    LBId = log.Id,
                    Notes = log.Notes,
                    IRNotes = ir.FileName,
                    LastIRCreatedTime = log.EventDateTime,
                    EventDateTime = eventTime,
                    EventDateTimeLocal = log.EventDateTimeLocal,
                    EventDateTimeLocalWithOffset = log.EventDateTimeLocalWithOffset,
                    EventDateTimeZone = log.EventDateTimeZone,
                    EventDateTimeZoneShort = log.EventDateTimeZoneShort,
                    EventDateTimeUtcOffsetMinute = log.EventDateTimeUtcOffsetMinute,
                    IrEntryType = log.IrEntryType ?? IrEntryType.Notification,
                    IsIRReportTypeEntry = true,
                    gpsCoordinates = log.GpsCoordinates ?? string.Empty
                });
            }

            return result;
        }



        /* One query per report, never one per row. The ids are the LBIds of a report's history rows,
           so the lookup is by primary key and covers rows whose guard log sits in the previous day's
           log book (scans just after midnight) as well. */
        public HashSet<int> GetPcarGuardLogIds(IEnumerable<int> guardLogIds)
        {
            var ids = guardLogIds?.Distinct().ToArray() ?? Array.Empty<int>();
            if (ids.Length == 0)
                return new HashSet<int>();

            return _context.GuardLogs
                .AsNoTracking()
                .Where(x => ids.Contains(x.Id) && x.IsEntryByPCAR)
                .Select(x => x.Id)
                .ToHashSet();
        }

        public Dictionary<int, string> GetGuardLogGpsCoordinates(IEnumerable<int> guardLogIds)
        {
            var ids = guardLogIds?.Distinct().ToArray() ?? Array.Empty<int>();
            if (ids.Length == 0)
                return new Dictionary<int, string>();

            return _context.GuardLogs
                .AsNoTracking()
                .Where(x => ids.Contains(x.Id) && x.GpsCoordinates != null && x.GpsCoordinates != "")
                .Select(x => new { x.Id, x.GpsCoordinates })
                .ToDictionary(x => x.Id, x => x.GpsCoordinates);
        }

        public List<ClientSiteRadioChecksActivityStatus_History> GetGuardFusionLogs(int[] clientSiteIds, DateTime logFromDate, DateTime logToDate, bool excludeSystemLogs)
        {
            //// Fetch GuardLogs
            //var GuardLogs = _context.GuardLogs
            //    .AsNoTracking()
            //    .Where(z => clientSiteIds.Contains(z.ClientSiteLogBook.ClientSiteId) &&
            //                // z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog &&
            //                z.ClientSiteLogBook.Date >= logFromDate &&
            //                z.ClientSiteLogBook.Date <= logToDate &&
            //                (!excludeSystemLogs || (excludeSystemLogs && (!z.IsSystemEntry || z.IrEntryType.HasValue))))
            //    .Include(z => z.GuardLogin)
            //    .Include(z => z.GuardLogin.Guard)
            //    .Include(z => z.GuardLogin.ClientSiteLogBook)
            //    .Include(z => z.GuardLogin.ClientSiteLogBook.ClientSite)
            //    .ToList();


            // Fetch GuardLogs
            var GuardLogs = _context.GuardLogs
                .AsNoTracking()
                .Where(z => clientSiteIds.Contains(z.ClientSiteLogBook.ClientSiteId) &&
                            // z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog &&
                            z.ClientSiteLogBook.Date >= logFromDate &&
                            z.ClientSiteLogBook.Date <= logToDate &&
                            (!excludeSystemLogs || (excludeSystemLogs && (!z.IsSystemEntry || z.IrEntryType.HasValue))))
                .ToList();


            var guardLogin = _context.GuardLogins
                .Where(z => z.ClientSiteLogBook.Date >= logFromDate && z.ClientSiteLogBook.Date <= logToDate)
                 .Include(z => z.Guard)
                .Include(z => z.ClientSiteLogBook)
                .Include(z => z.ClientSiteLogBook.ClientSite)
                .ToList();

            foreach (var g in GuardLogs)
            {
                g.GuardLogin = guardLogin.FirstOrDefault(x => x.Id == g.GuardLoginId);
            }


            // Fetch SW logs
            //        var activityTypes = new[] { "SW", "KV" }; // Add the activity types you want to include
            //        var data = _context.ClientSiteRadioChecksActivityStatus_History
            //.Where(z => z.ClientSiteId.HasValue &&
            //            clientSiteIds.Contains(z.ClientSiteId.Value) &&
            //            z.EventDateTime.Date >= logFromDate.Date &&
            //            z.EventDateTime.Date <= logToDate.Date &&
            //            activityTypes.Contains(z.ActivityType)) // Check if ActivityType is in the list
            //.ToList();
            //Modified by Dileep on 30-09-2023 to append ActivityDescription to Notes for KV type
            var activityTypes = new[] { "SW", "KV", "LB", "IR" };

            var data = _context.ClientSiteRadioChecksActivityStatus_History
                .AsNoTracking()
                .Where(z => z.ClientSiteId.HasValue &&
                            clientSiteIds.Contains(z.ClientSiteId.Value) &&
                            z.EventDateTime.Date >= logFromDate.Date &&
                            z.EventDateTime.Date <= logToDate.Date &&
                            activityTypes.Contains(z.ActivityType))
                .ToList(); // get full entity with all fields

            // now adjust Notes in memory
            foreach (var item in data)
            {
                var type = item.ActivityType?.Trim();

                switch (type)
                {
                    case "KV":
                        item.Notes = $"{item.Notes ?? ""} {item.ActivityDescription ?? ""}".Trim();
                        break;

                    case "LB":
                        if (item.LBId != null)
                        {
                            var tmplog = GuardLogs.Where(x => x.Id == item.LBId).FirstOrDefault();
                            item.IrEntryType = tmplog?.IrEntryType ?? null;
                            item.gpsCoordinates = tmplog?.GpsCoordinates ?? string.Empty;
                            item.EventDateTime = item.EventDateTimeLocal ?? item.EventDateTime;
                        }
                        break;  // Ensure break is always hit

                    case "SW":
                        if (item.LBId != null)
                        {
                            var tmplog = GuardLogs.Where(x => x.Id == item.LBId).FirstOrDefault();
                            item.IrEntryType = tmplog?.IrEntryType ?? null;
                            item.gpsCoordinates = tmplog?.GpsCoordinates ?? string.Empty;
                            /* tmplog can be null, as the two lines above already allow for.
                               GuardLogs is filtered on the logbook's Date while these rows are
                               filtered on EventDateTime, so a scan just after midnight belongs
                               to the previous day's logbook and is not in GuardLogs at all -
                               3 rows on site 140 at 00:47 on 01-Aug did exactly that and threw
                               a NullReferenceException here. IsOfflineRecord is a non-nullable
                               bool, so "?. == true" is identical whenever tmplog exists; when it
                               does not, the else branch below reads only item fields and the row
                               still renders. */
                            if (tmplog?.IsOfflineRecord == true && item.EventDateTimeLocal.HasValue)
                            {
                                item.EventDateTime = item.EventDateTimeLocal.Value;
                            }
                            else
                            {
                                if(item.EventDateTimeServerOffsetMinute.HasValue && item.EventDateTimeUtcOffsetMinute.HasValue)
                                {
                                    if(item.EventDateTimeServerOffsetMinute.Value != item.EventDateTimeUtcOffsetMinute.Value)
                                    { 
                                        // In case of Timezone Difference
                                        // Convert server datetime to utc time
                                        var server_utc_datetime = item.EventDateTime.AddMinutes(-item.EventDateTimeServerOffsetMinute.Value);                                       
                                        // Convert UTC -> Local
                                        DateTime localTime = server_utc_datetime.AddMinutes(item.EventDateTimeUtcOffsetMinute.Value);
                                        item.EventDateTime = localTime;
                                    }
                                }
                            }
                        }
                        else if(item.EventDateTimeLocal != null)
                        {
                            item.EventDateTime = item.EventDateTimeLocal.Value;
                        }
                        break;

                    case "IR":
                        if (item.IRId != null)
                        {
                            item.IrEntryType = IrEntryType.Notification;
                        }
                        break;
                }
            }


            // Check for GMT timezone
            var checkGMT = GuardLogs
                .Where(x => !string.IsNullOrEmpty(x.EventDateTimeZoneShort) && (x.EventType == 0))
                .Select(x => x.EventDateTimeZoneShort)
                .FirstOrDefault();

            // Convert GuardLogs to the same model
            //    var unifiedGuardLogs = GuardLogs.Select(log => new ClientSiteRadioChecksActivityStatus_History
            //    {
            //        ClientSiteId = log.ClientSiteLogBook?.ClientSiteId ?? 0, // Default to 0 if null
            //        NotificationCreatedTime = log.EventDateTime,
            //        LBId = log.Id,
            //        Notes = log.Notes,
            //        ActivityType = log.IsIRReportTypeEntry ? "IR" : "LB", // Set ActivityType based on IsIRReportTypeEntry
            //        SiteName = log.ClientSiteLogBook?.ClientSite?.Name, // Null check for ClientSite
            //        GuardName = log.GuardLogin?.Guard != null
            //? $"[{log.GuardLogin.Guard.Initial}] {log.GuardLogin.Guard.Name}"
            //: null, // Null check for Guard
            //        EventDateTimeZoneShort = checkGMT,
            //        EventDateTime = log.EventDateTime,
            //        EventDateTimeLocal = log.EventDateTimeLocal,
            //        gpsCoordinates = log.GpsCoordinates,
            //        GuardId = log.GuardLogin?.GuardId,
            //        IrEntryType = log.IrEntryType,
            //        IsIRReportTypeEntry = log.IsIRReportTypeEntry

            //    }).ToList();

            // Update SW data with timezone and datetime adjustments
            if (!string.IsNullOrEmpty(checkGMT))
            {
                foreach (var item in data.Where(x => string.IsNullOrEmpty(x.EventDateTimeZoneShort)))
                {
                    item.EventDateTimeZoneShort = checkGMT;
                    item.EventDateTime = item.LastSWCreatedTime ?? item.EventDateTime;
                    item.EventDateTimeLocal = item.LastSWCreatedTime ?? item.EventDateTime;
                }
            }

            // Logbook IRs the trigger never copied to Fusion (no GuardId), guard "Un known".
            data.AddRange(GetLogbookIrsMissingFromFusion(clientSiteIds, logFromDate, logToDate));

            // Combine LB and SW logs
            var combinedData = data.OrderBy(z => z.EventDateTime).ToList();

            // After the time/notes adjustments above, so rows compare as they are displayed.
            // One scan can be stored more than once (same guard, tag, minute); show it once.
            return DuplicateRecordFilter.RemoveDuplicateFusionLogs(combinedData);
        }

        //p6-102 Add Photo -start
        public void SaveGuardLogDocumentImages(GuardLogsDocumentImages guardLogDocumentImages)
        {
            if (guardLogDocumentImages.Id == 0)
            {
                _context.GuardLogsDocumentImages.Add(new GuardLogsDocumentImages()
                {
                    ImagePath = guardLogDocumentImages.ImagePath,
                    IsRearfile = guardLogDocumentImages.IsRearfile,
                    IsTwentyfivePercentfile = guardLogDocumentImages.IsTwentyfivePercentfile,
                    GuardLogId = guardLogDocumentImages.GuardLogId,
                    IsVideo = guardLogDocumentImages.IsVideo

                });
            }
            //else
            //{
            //    var guardLogToUpdate = _context.GuardLogsDocumentImages.SingleOrDefault(x => x.Id == guardLogDocumentImages.Id);
            //    if (guardLogToUpdate == null)
            //        throw new InvalidOperationException();

            //    guardLogToUpdate.Notes = guardLogDocumentImages.Notes;
            //}
            _context.SaveChanges();
        }

        public void DeleteGuardLogDocumentImagesByLogId(int guardLogId, string fileName)
        {
            var image = _context.GuardLogsDocumentImages
                .FirstOrDefault(x => x.GuardLogId == guardLogId &&
                                     x.ImagePath.EndsWith(fileName));

            if (image != null)
            {
                _context.GuardLogsDocumentImages.Remove(image);
                _context.SaveChanges();
            }


            //Also remove linked logid images
            var linkedGuardLogs = _context.GuardLogsLinked.Where(x => x.GuardLogId == guardLogId).ToList();
            if (linkedGuardLogs.Any())
            {
                foreach (var r in linkedGuardLogs)
                {
                    var linkedguardLogImageToRemove = _context.GuardLogsDocumentImages.FirstOrDefault(x => x.GuardLogId == r.LinkedGuardLogId &&
                                     x.ImagePath.EndsWith(fileName));
                    if (linkedguardLogImageToRemove != null)
                    {
                        _context.Remove(linkedguardLogImageToRemove);
                    }
                }
            }

            // Deleting if image is deleted from PCAR site
            var reverselinkedGuardLogs = _context.GuardLogsLinked.Where(x => x.LinkedGuardLogId == guardLogId).ToList();
            if (reverselinkedGuardLogs.Any())
            {
                foreach (var r in reverselinkedGuardLogs)
                {
                    var reverselinkedguardLogImageToRemove = _context.GuardLogsDocumentImages.FirstOrDefault(x => x.GuardLogId == r.GuardLogId &&
                                     x.ImagePath.EndsWith(fileName));
                    if (reverselinkedguardLogImageToRemove != null)
                    {
                        _context.Remove(reverselinkedguardLogImageToRemove);
                    }
                }                
            }

            _context.SaveChanges();

        }
        public List<GuardLogsDocumentImages> GetGuardLogDocumentImaes(int LogId)
        {
            var result = new List<GuardLogsDocumentImages>();
            result = _context.GuardLogsDocumentImages
                           .Where(z => z.GuardLogId == LogId)
                           .OrderBy(z => z.ImagePath)
                           .ToList();


            return result;
        }

        public List<GuardLogsDocumentImages> GetGuardLogDocumentImaes(int[] logIds)
        {
            if (logIds == null || logIds.Length == 0)
                return new List<GuardLogsDocumentImages>();

            return _context.GuardLogsDocumentImages
                .Where(z => z.GuardLogId != null && logIds.Contains(z.GuardLogId.Value))
                .OrderBy(z => z.ImagePath)
                .ToList();
        }


        //p6-102 Add Photo -end
        public List<GuardLogsDocumentImages> GetGuardLogDocumentImaesById(int Id)
        {
            var result = new List<GuardLogsDocumentImages>();
            result = _context.GuardLogsDocumentImages
                           .Where(z => z.Id == Id)

                           .ToList();


            return result;
        }
        public void DeleteGuardLogDocumentImaes(int id)
        {
            var guardLogDocumentImaes = _context.GuardLogsDocumentImages.SingleOrDefault(i => i.Id == id);
            int GuardLogId = 0;
            string fileName = "";
            if (guardLogDocumentImaes != null)
            {
                GuardLogId = guardLogDocumentImaes.GuardLogId.HasValue ? guardLogDocumentImaes.GuardLogId.Value : 0;
                fileName = Path.GetFileName(guardLogDocumentImaes.ImageFile.Replace('\\', '/')); ;
                _context.Remove(guardLogDocumentImaes);
                _context.SaveChanges();

                //Also remove linked logid images
                var linkedGuardLogs = _context.GuardLogsLinked.Where(x => x.GuardLogId == GuardLogId).ToList();
                if (linkedGuardLogs.Any())
                {
                    foreach (var r in linkedGuardLogs)
                    {
                        var linkedguardLogImageToRemove = _context.GuardLogsDocumentImages.FirstOrDefault(x => x.GuardLogId == r.LinkedGuardLogId &&
                                         x.ImagePath.EndsWith(fileName));
                        if (linkedguardLogImageToRemove != null)
                        {
                            _context.Remove(linkedguardLogImageToRemove);
                        }
                    }
                }

                // Deleting if image is deleted from PCAR site
                var reverselinkedGuardLogs = _context.GuardLogsLinked.Where(x => x.LinkedGuardLogId == GuardLogId).ToList();
                if (reverselinkedGuardLogs.Any())
                {
                    foreach (var r in reverselinkedGuardLogs)
                    {
                        var reverselinkedguardLogImageToRemove = _context.GuardLogsDocumentImages.FirstOrDefault(x => x.GuardLogId == r.GuardLogId &&
                                         x.ImagePath.EndsWith(fileName));
                        if (reverselinkedguardLogImageToRemove != null)
                        {
                            _context.Remove(reverselinkedguardLogImageToRemove);
                        }
                    }
                }

                _context.SaveChanges();
            }
        }
        public List<ClientSiteRadioChecksActivityStatus_History> GetGuardFusionLogsWithToDate(DateTime FromDate, DateTime ToDate)
        {
            //var data = _context.ClientSiteRadioChecksActivityStatus_History
            //.Where(z => z.ClientSiteId == clientSiteId )
            //.ToList();

            var data = _context.ClientSiteRadioChecksActivityStatus_History
                .AsNoTracking()
               .Where(z => z.EventDateTime >= FromDate && z.EventDateTime < ToDate.AddDays(1))
               .Include(z => z.ClientSite).ThenInclude(x => x.ClientType)
               .ToList();

            var returnData = data.OrderBy(z => z.EventDateTime)
                .ToList();

            return DuplicateRecordFilter.RemoveDuplicateFusionLogs(returnData);
        }
        public List<ClientSiteRadioCheck> GetClientSiteRadioChecksWithDate(DateTime FromDate, DateTime ToDate)
        {
            return _context.ClientSiteRadioChecks.Where(z => z.CheckedAt >= FromDate && z.CheckedAt <= ToDate).ToList();
        }


        public void SaveUserLoginHistoryDetails(LoginUserHistory loginUserHistory)
        {


            _context.LoginUserHistory.Add(loginUserHistory);
            _context.SaveChanges();




        }
        public List<ClientSiteRadioChecksActivityStatus> GetActiveGuardIncidentReportHistoryForRC(List<IncidentReport> IncidentReportHistory)
        {
            var newirh = new List<ClientSiteRadioChecksActivityStatus>();

            foreach (var item in IncidentReportHistory)
            {
                newirh.Add(_context.ClientSiteRadioChecksActivityStatus.Where(x => x.GuardId == item.GuardId && x.IRId == item.Id).Include(x => x.ClientSite).
                    Include(x => x.IncidentReport).OrderByDescending(x => x.LastIRCreatedTime).FirstOrDefault());

            }


            return newirh;
        }
        public List<ClientSiteRadioChecksActivityStatus_History> GetActiveGuardIncidentReportHistoryForRCNew(int clientSiteId, int guardId)
        {
            List<ClientSiteRadioChecksActivityStatus_History> newrl = new List<ClientSiteRadioChecksActivityStatus_History>();
            if ((clientSiteId == 0) || (guardId == 0))
            {
                return newrl;
            }

            var newirh = _context.ClientSiteRadioChecksActivityStatus_History.Where(x => x.GuardId == guardId && !string.IsNullOrEmpty(x.IRId.ToString()))
                .Include(x => x.ClientSite)
                        .Include(x => x.IncidentReport)
                        .OrderByDescending(x => x.LastIRCreatedTime)
                        .Take(1)
                    .ToList();


            return newirh;
        }
        public List<IncidentReport> GetActiveGuardIncidentReportHistoryForAdmin(int guardId)
        {
            List<IncidentReport> irl = new List<IncidentReport>();
            if (guardId == 0)
            {
                return irl;
            }

            var irh = _context.IncidentReports.Where(x => x.GuardId == guardId) // && x.ClientSiteId == clientSiteId
                .Include(x => x.ClientSite)
                .OrderByDescending(x => x.CreatedOn)
                .Take(1).ToList();
            return irh;
        }

        public List<LanguageMaster> GetLanguages()
        {
            return _context.LanguageMaster.Where(x => x.IsDeleted == false)
                .OrderBy(x => x.Language).ToList();
        }
        public List<LanguageDetails> GetLanguageDetails(int GuardID)
        {
            return _context.LanguageDetails
                .Include(x => x.LanguageMaster)
                .Where(x => x.GuardId == GuardID)
                .OrderBy(x => x.Id).ToList();
        }
        public void SaveLanguages(LanguageMaster languageMaster)
        {
            if (languageMaster.Id == -1)
            {
                languageMaster.Id = 0;
                _context.LanguageMaster.Add(languageMaster);
            }
            else
            {
                var languageToUpdate = _context.LanguageMaster.SingleOrDefault(x => x.Id == languageMaster.Id);
                if (languageToUpdate != null)
                {
                    languageToUpdate.Language = languageMaster.Language;
                    languageToUpdate.IsDeleted = false;

                }
            }
            _context.SaveChanges();
        }
        public void DeleteLanguage(int id)
        {
            var languageToDelete = _context.LanguageMaster.SingleOrDefault(x => x.Id == id);
            if (languageToDelete != null)
                languageToDelete.IsDeleted = true;
            _context.SaveChanges();
        }


        public List<GuardHoursByQuarterViewModel> GetGuardWorkingHoursInQuater()
        {
            ////var param1 = new SqlParameter();
            ////param1.ParameterName = "@pattern";
            ////param1.SqlDbType = SqlDbType.VarChar;
            ////param1.SqlValue = pattern;
            return _context.GuardHoursByQuarterViewModel.FromSqlRaw($"EXEC GetGuardHoursByQuarter").ToList();

        }



        public void TwoHourNoActivityNotificationForGuard()
        {
            try
            {
                // Find all active logins
                var allActiveLogins = _context.ClientSiteRadioChecksActivityStatus
                    .Where(a => a.GuardLoginTime != null
                        && a.GuardLogoutTime == null
                        && a.ClientSiteId != null && a.NotificationType == null
                        && !_context.RCActionList
                              .Where(rc => rc.IsRCBypass)
                              .Select(rc => rc.ClientSiteID)
                              .Contains(a.ClientSiteId))
                    .ToList();

                var clientSiteIds = allActiveLogins.Select(x => x.ClientSiteId).Distinct().ToList();
                var kpiSettings = _context.ClientSiteKpiSettings.Where(x => clientSiteIds.Contains(x.ClientSiteId)).ToList();

                foreach (var login in allActiveLogins)
                {
                    try
                    {
                        // Task: TimeZone_Alarm_Discrepancy_Fix -- Added by Antigravity - 17-02-2026 - Start
                        // Get site-specific UTC offset from KpiSetting
                        int utcOffsetMinutes = 600; // Default to AEST (UTC+10)
                        var siteSetting = kpiSettings.FirstOrDefault(x => x.ClientSiteId == login.ClientSiteId);
                        if (siteSetting != null && !string.IsNullOrEmpty(siteSetting.TimezoneString))
                        {
                            try
                            {
                                var tz = TimeZoneInfo.FindSystemTimeZoneById(siteSetting.TimezoneString);
                                utcOffsetMinutes = (int)tz.GetUtcOffset(DateTime.UtcNow).TotalMinutes;
                            }
                            catch { }
                        }
                        var siteLocalNow = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute(utcOffsetMinutes);
                        // Task: TimeZone_Alarm_Discrepancy_Fix -- End

                        // Fetch all activities for the same GuardId and ClientSite
                        var activities = _context.ClientSiteRadioChecksActivityStatus
                            .Where(a => a.ClientSiteId == login.ClientSiteId
                                && a.GuardId == login.GuardId
                                && a.GuardLoginTime == null && a.ActivityType != null
                                && a.NotificationType == null)
                            .ToList();

                        if (activities.Any())
                        {
                            foreach (var activity in activities)
                            {
                                activity.NotificationCreatedTime = GetLatestNotificationTime(activity);
                            }

                            var lastActivity = activities
                                .OrderByDescending(a => a.NotificationCreatedTime)
                                .FirstOrDefault();

                            if (lastActivity != null &&
                                lastActivity.NotificationCreatedTime.HasValue &&
                                (siteLocalNow - lastActivity.NotificationCreatedTime.Value).TotalHours > 2 &&
                                !HasNotificationBeenSentRecently(lastActivity.GuardId, lastActivity.ClientSiteId, siteLocalNow))
                            {
                                // Send notification
                                CreateLogBookStampFor2hoursNoActivity(lastActivity.ClientSiteId, lastActivity.GuardId, lastActivity.NotificationCreatedTime, siteLocalNow, utcOffsetMinutes);

                                // Log the notification
                                LogNotification(lastActivity.GuardId, lastActivity.ClientSiteId, siteLocalNow);
                            }
                        }
                        else
                        {
                            if (login.GuardLoginTime.HasValue &&
                                (siteLocalNow - login.GuardLoginTime.Value).TotalHours > 2 &&
                                !HasNotificationBeenSentRecently(login.GuardId, login.ClientSiteId, siteLocalNow))
                            {
                                // Send notification
                                CreateLogBookStampFor2hoursNoActivity(login.ClientSiteId, login.GuardId, login.GuardLoginTime, siteLocalNow, utcOffsetMinutes);

                                // Log the notification
                                LogNotification(login.GuardId, login.ClientSiteId, siteLocalNow);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing login for GuardId {login.GuardId} at ClientSite {login.ClientSite}: {ex.Message}");
                    }
                }

                // Save changes to the database
                _context.SaveChanges();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Critical error in TwoHourNoActivityNotificationForGuard: {ex.Message}");
            }
        }

        // Helper method to get the latest NotificationCreatedTime from activity fields
        private DateTime? GetLatestNotificationTime(ClientSiteRadioChecksActivityStatus activity)
        {
            return new[]
            {
      activity.LastIRCreatedTime,
      activity.LastKVCreatedTime,
      activity.LastLBCreatedTime,
      activity.LastSWCreatedTime
  }.Where(t => t.HasValue).Max();
        }

        // Helper method to check if a notification has been sent recently
        private bool HasNotificationBeenSentRecently(int guardId, int clientSiteId, DateTime siteLocalNow)
        {
            var cutoffTime = siteLocalNow.AddMinutes(-120); // Change the time window as needed
            return _context.GuardTwoHourNoActivityNotificationLog
                .Any(log => log.GuardId == guardId &&
                            log.ClientSiteId == clientSiteId &&
                            log.NotificationTime > cutoffTime);
        }

        // Helper method to log a notification
        private void LogNotification(int guardId, int clientSiteId, DateTime siteLocalNow)
        {
            _context.GuardTwoHourNoActivityNotificationLog.Add(new GuardTwoHourNoActivityNotificationLog
            {
                GuardId = guardId,
                ClientSiteId = clientSiteId,
                NotificationTime = siteLocalNow
            });
            _context.SaveChanges();
        }







        //public void TwoHourNoActivityNotificationForGaurd()
        //{


        //    // Find all active logins
        //    var allActiveLogins = _context.ClientSiteRadioChecksActivityStatus
        //        .Where(a => a.GuardLoginTime != null
        //            && a.GuardLogoutTime == null
        //            && a.ClientSiteId != null
        //            && !_context.RCActionList
        //                  .Where(rc => rc.IsRCBypass)
        //                  .Select(rc => rc.ClientSiteID)
        //                  .Contains(a.ClientSiteId))
        //        .ToList();

        //    foreach (var login in allActiveLogins)
        //    {
        //        // Fetch all activities for the same GuardId and ClientSite
        //        var activities = _context.ClientSiteRadioChecksActivityStatus
        //            .Where(a => a.ClientSite == login.ClientSite
        //                && a.GuardId == login.GuardId
        //                && a.GuardLoginTime != null
        //                && a.NotificationType == null)
        //            .ToList();


        //        if (activities.Any())
        //        {
        //            // Update NotificationCreatedTime based on available fields
        //            foreach (var activity in activities)
        //            {
        //                if (activity.LastIRCreatedTime != null)
        //                    activity.NotificationCreatedTime = activity.LastIRCreatedTime;
        //                if (activity.LastKVCreatedTime != null)
        //                    activity.NotificationCreatedTime = activity.LastKVCreatedTime;
        //                if (activity.LastLBCreatedTime != null)
        //                    activity.NotificationCreatedTime = activity.LastLBCreatedTime;
        //                if (activity.LastSWCreatedTime != null)
        //                    activity.NotificationCreatedTime = activity.LastSWCreatedTime;
        //            }

        //            // Find the last activity based on NotificationCreatedTime
        //            var lastActivity = activities
        //                .OrderByDescending(a => a.NotificationCreatedTime)
        //                .FirstOrDefault();

        //            if (lastActivity != null)
        //            {
        //                // Check if the last activity is more than two hours old
        //                if (lastActivity.NotificationCreatedTime.HasValue &&
        //                    (DateTime.Now - lastActivity.NotificationCreatedTime.Value).TotalHours > 2)
        //                {
        //                    // Send a notification to the guard
        //                    CreateLogBookStampFor2hoursNoActivity(lastActivity.ClientSiteId, lastActivity.GuardId);
        //                }
        //            }


        //        }
        //        else
        //        {
        //            /* only login exist then check if no actvity after login with in 2hours*/
        //            if (login.GuardLoginTime.HasValue &&
        //                   (DateTime.Now - login.GuardLoginTime.Value).TotalHours > 2)
        //            {
        //                CreateLogBookStampFor2hoursNoActivity(login.ClientSiteId, login.GuardId);
        //            }

        //        }

        //    }
        //}

        public void CreateLogBookStampFor2hoursNoActivity(int ClientSiteID, int GuardId, DateTime? LastActvity, DateTime siteLocalNow, int offsetMinutes)
        {
            /* Check if NoGuardLogin event type exists in the logbook for the date if not create entry */
            // Check if Logbook id exists for the date create new logbookid
            var logbookdate = DateTime.Today;
            var logbooktype = LogBookType.DailyGuardLog;
            //var logBookId = GetClientSiteLogBookIdByLogBookMaxID(ClientSiteID, logbooktype, out logbookdate);
            var logBookId = _logbookDataService.GetNewOrExistingClientSiteLogBookId(ClientSiteID, logbooktype);
            var ClientSiteName = GetClientSites(ClientSiteID).FirstOrDefault().Name;
            var checklogbookEntry = _context.GuardLogs.Where(x => x.ClientSiteLogBookId == logBookId && x.EventType == (int)GuardLogEventType.NoGuardLogin).ToList();

            var guardName = GetGuards(GuardId).Name;
            var subject = "Caution Alarm: There has been '0' activity in KV & LB and SW for 2 hours from guard [" + guardName + "]. There is also no IR currently to justify KPI low performance.Last Activity time: " + LastActvity?.ToString("dd/MM/yy HH:mm");
            if (checklogbookEntry.Count < 1)
            {
                var guardLog = new GuardLog()
                {
                    ClientSiteLogBookId = logBookId,
                    EventDateTime = siteLocalNow,
                    Notes = subject,
                    EventType = (int)GuardLogEventType.NoGuardLogin,
                    IsSystemEntry = true,
                    EventDateTimeLocal = siteLocalNow,
                    EventDateTimeLocalWithOffset = new DateTimeOffset(siteLocalNow, TimeSpan.FromMinutes(offsetMinutes)),
                    EventDateTimeZone = TimeZoneHelper.GetCurrentTimeZone(),
                    EventDateTimeZoneShort = TimeZoneHelper.GetCurrentTimeZoneShortName(),
                    EventDateTimeUtcOffsetMinute = offsetMinutes,
                    PlayNotificationSound = false,
                    IrEntryType = IrEntryType.Notification
                };
                SaveGuardLog(guardLog);
                LogBookEntryFromRcControlRoomMessages(0, 0, subject, ClientSiteName, IrEntryType.Notification, 1, 0, guardLog);
            }
        }
        public void SaveTestQuestionSettings(TrainingTestQuestionSettings testQuestionSettings)
        {
            if (testQuestionSettings.Id == -1)
            {
                testQuestionSettings.Id = 0;
                _context.TrainingTestQuestionSettings.Add(testQuestionSettings);
            }
            else
            {
                var testQuestionSettingsToUpdate = _context.TrainingTestQuestionSettings.SingleOrDefault(x => x.Id == testQuestionSettings.Id);
                if (testQuestionSettingsToUpdate != null)
                {
                    testQuestionSettingsToUpdate.Id = testQuestionSettings.Id;
                    testQuestionSettingsToUpdate.IsDeleted = testQuestionSettings.IsDeleted;
                    testQuestionSettingsToUpdate.CourseDurationId = testQuestionSettings.CourseDurationId;
                    testQuestionSettingsToUpdate.TestDurationId = testQuestionSettings.TestDurationId;
                    testQuestionSettingsToUpdate.PassMarkId = testQuestionSettings.PassMarkId;
                    testQuestionSettingsToUpdate.AttemptsId = testQuestionSettings.AttemptsId;
                    testQuestionSettingsToUpdate.CertificateExpiryId = testQuestionSettings.CertificateExpiryId;
                    testQuestionSettingsToUpdate.HRSettingsId = testQuestionSettings.HRSettingsId;
                    testQuestionSettingsToUpdate.IsCertificateExpiry = testQuestionSettings.IsCertificateExpiry;
                    testQuestionSettingsToUpdate.IsCertificateWithQAndADump = testQuestionSettings.IsCertificateWithQAndADump;
                    testQuestionSettingsToUpdate.IsCertificateHoldUntilPracticalTaken = testQuestionSettings.IsCertificateHoldUntilPracticalTaken;
                    testQuestionSettingsToUpdate.IsAnonymousFeedback = testQuestionSettings.IsAnonymousFeedback;


                }
            }
            _context.SaveChanges();
        }
        //p5-Issue-20-Instructor-start
        public List<TrainingInstructor> GetTrainingInstructorNameandPositionFields()
        {
            return _context.TrainingInstructor.Where(x => x.IsDeleted == false)
                .OrderBy(x => x.Name)
                .ToList();
        }
        public void SaveTrainingInstructorNameandPositionFields(TrainingInstructor trainingInstructor)
        {
            if (trainingInstructor.Id == -1)
            {
                trainingInstructor.Id = 0;
                _context.TrainingInstructor.Add(trainingInstructor);
            }
            else
            {
                var trainingInstructorFieldUpdate = _context.TrainingInstructor.SingleOrDefault(x => x.Id == trainingInstructor.Id);
                if (trainingInstructorFieldUpdate != null)
                {
                    trainingInstructorFieldUpdate.Name = trainingInstructor.Name;
                    trainingInstructorFieldUpdate.Position = trainingInstructor.Position;
                }
            }
            _context.SaveChanges();
        }
        public void DeleteTrainingInstructorNameandPositionFields(int id)
        {
            var TrainingInstructorFieldToDelete = _context.TrainingInstructor.SingleOrDefault(x => x.Id == id);
            //if (TrainingInstructorFieldToDelete == null)
            //    throw new InvalidOperationException();

            //_context.Remove(TrainingInstructorFieldToDelete);
            if (TrainingInstructorFieldToDelete != null)
            {
                TrainingInstructorFieldToDelete.IsDeleted = true;
            }
            _context.SaveChanges();
        }
        //p5-Issue-20-Instructor-end
        public int SaveTestQuestions(TrainingTestQuestions trainingQuestions)
        {

            if (trainingQuestions.Id == -1)
            {
                trainingQuestions.Id = 0;

                _context.TrainingTestQuestions.Add(trainingQuestions);
            }
            else
            {
                var updateTestQuestion = _context.TrainingTestQuestions.SingleOrDefault(x => x.Id == trainingQuestions.Id);
                updateTestQuestion.QuestionNoId = trainingQuestions.QuestionNoId;
                updateTestQuestion.TQNumberId = trainingQuestions.TQNumberId;
                updateTestQuestion.Question = trainingQuestions.Question;
                updateTestQuestion.IsDeleted = trainingQuestions.IsDeleted;

            }

            _context.SaveChanges();




            return trainingQuestions.Id;
        }
        public void SaveTestQuestionsAnswers(int testQuestionId, List<TrainingTestQuestionsAnswers> trainingAnswers)
        {

            var getTestQuestionAnsweres = _context.TrainingTestQuestionsAnswers.Where(x => x.TrainingTestQuestionsId == testQuestionId).ToList();
            if (getTestQuestionAnsweres.Count() > 0)
            {
                DeleteTestQuestionAnswers(testQuestionId);
            }
            TrainingTestQuestionsAnswers trainingAnswersDetails = new TrainingTestQuestionsAnswers();
            foreach (var item in trainingAnswers)
            {
                trainingAnswersDetails.Id = 0;
                trainingAnswersDetails.TrainingTestQuestionsId = item.TrainingTestQuestionsId;
                trainingAnswersDetails.IsAnswer = item.IsAnswer;
                trainingAnswersDetails.Options = item.Options;
                trainingAnswersDetails.IsDeleted = false;
                _context.TrainingTestQuestionsAnswers.Add(trainingAnswersDetails);
                _context.SaveChanges();
            }

        }
        public void DeleteTestQuestionAnswers(int questionId)
        {
            var guardLotesToDelete = _context.TrainingTestQuestionsAnswers.Where(x => x.TrainingTestQuestionsId == questionId && x.IsDeleted == false).ToList();
            if (guardLotesToDelete == null)
                throw new InvalidOperationException();
            foreach (var item in guardLotesToDelete)
            {
                item.IsDeleted = true;

                //_context.Remove(item);
                _context.SaveChanges();
            }
        }

        public void DeleteTestQuestions(int testQuestionId)
        {

            var getTestQuestionAnsweres = _context.TrainingTestQuestionsAnswers.Where(x => x.TrainingTestQuestionsId == testQuestionId && x.IsDeleted == false).ToList();
            if (getTestQuestionAnsweres.Count() > 0)
            {
                DeleteTestQuestionAnswers(testQuestionId);
            }
            var getTestQuestions = _context.TrainingTestQuestions.Where(x => x.Id == testQuestionId && x.IsDeleted == false).ToList();
            foreach (var item in getTestQuestions)
            {
                // _context.Remove(item);
                item.IsDeleted = true;
                _context.SaveChanges();
            }

        }
        public int SaveFeedbackQuestions(TrainingTestFeedbackQuestions feedbackQuestions)
        {

            if (feedbackQuestions.Id == -1)
            {
                feedbackQuestions.Id = 0;

                _context.TrainingTestFeedbackQuestions.Add(feedbackQuestions);
            }
            else
            {
                var updateFeedbackQuestion = _context.TrainingTestFeedbackQuestions.SingleOrDefault(x => x.Id == feedbackQuestions.Id);
                updateFeedbackQuestion.QuestionNoId = feedbackQuestions.QuestionNoId;
                updateFeedbackQuestion.Question = feedbackQuestions.Question;
                updateFeedbackQuestion.IsDeleted = feedbackQuestions.IsDeleted;

            }

            _context.SaveChanges();




            return feedbackQuestions.Id;
        }
        public void SaveFeedbackQuestionsAnswers(int feedbackQuestionId, List<TrainingTestFeedbackQuestionsAnswers> feedbackAnswers)
        {

            var getFeedbackQuestionAnsweres = _context.TrainingTestFeedbackQuestionsAnswers.Where(x => x.TrainingTestFeedbackQuestionsId == feedbackQuestionId && x.IsDeleted == false).ToList();
            if (getFeedbackQuestionAnsweres.Count() > 0)
            {
                DeleteFeedbackQuestionAnswers(feedbackQuestionId);
            }
            TrainingTestFeedbackQuestionsAnswers feedbackAnswersDetails = new TrainingTestFeedbackQuestionsAnswers();
            foreach (var item in feedbackAnswers)
            {
                feedbackAnswersDetails.Id = 0;
                feedbackAnswersDetails.TrainingTestFeedbackQuestionsId = item.TrainingTestFeedbackQuestionsId;
                feedbackAnswersDetails.Options = item.Options;
                feedbackAnswersDetails.IsDeleted = false;
                _context.TrainingTestFeedbackQuestionsAnswers.Add(feedbackAnswersDetails);
                _context.SaveChanges();
            }

        }
        public void DeleteFeedbackQuestionAnswers(int questionId)
        {
            var guardLotesToDelete = _context.TrainingTestFeedbackQuestionsAnswers.Where(x => x.TrainingTestFeedbackQuestionsId == questionId && x.IsDeleted == false).ToList();
            if (guardLotesToDelete == null)
                throw new InvalidOperationException();
            foreach (var item in guardLotesToDelete)
            {
                item.IsDeleted = true;
                //_context.Remove(item);
                _context.SaveChanges();
            }
        }
        public void DeleteFeedbanckQuestions(int feedbackQuestionId)
        {

            var getTestQuestionAnsweres = _context.TrainingTestFeedbackQuestionsAnswers.Where(x => x.TrainingTestFeedbackQuestionsId == feedbackQuestionId && x.IsDeleted == false).ToList();
            if (getTestQuestionAnsweres.Count() > 0)
            {
                DeleteFeedbackQuestionAnswers(feedbackQuestionId);
            }
            var getTestQuestions = _context.TrainingTestFeedbackQuestions.Where(x => x.Id == feedbackQuestionId && x.IsDeleted == false).ToList();
            foreach (var item in getTestQuestions)
            {
                item.IsDeleted = true;
                //_context.Remove(item);
                _context.SaveChanges();
            }

        }
        public void DeleteTrainingCourseInstructor(int id)
        {


            var getTestQuestions = _context.TrainingCourseInstructor.Where(x => x.Id == id).ToList();
            foreach (var item in getTestQuestions)
            {
                _context.Remove(item);
                _context.SaveChanges();
            }

        }
        public List<TrainingLocation> GetTrainingLocation()
        {
            return _context.TrainingLocation.Where(x => x.IsDeleted == false)
                .OrderBy(x => x.Location == "Online" ? 0 : 1) // "Online" gets priority
            .ThenBy(x => x.Location).ToList();
            //.OrderBy(x => x.Location).ToList();
        }
        public void SaveTrainingLocation(TrainingLocation trainingLocation)
        {
            if (trainingLocation.Id == -1)
            {
                trainingLocation.Id = 0;
                _context.TrainingLocation.Add(trainingLocation);
            }
            else
            {
                var traininglocationToUpdate = _context.TrainingLocation.SingleOrDefault(x => x.Id == trainingLocation.Id);
                if (traininglocationToUpdate != null)
                {
                    traininglocationToUpdate.Location = trainingLocation.Location;
                    traininglocationToUpdate.IsDeleted = false;

                }
            }
            _context.SaveChanges();
        }
        public void DeleteTrainingLocation(int id)
        {
            var trainingLocationToDelete = _context.TrainingLocation.SingleOrDefault(x => x.Id == id);
            if (trainingLocationToDelete != null)
                trainingLocationToDelete.IsDeleted = true;
            _context.SaveChanges();
        }
        public void SaveTrainingCourseCertificateRPL(TrainingCourseCertificateRPL trainingCertificateRPL)
        {
            if (trainingCertificateRPL.Id == -1)
            {
                trainingCertificateRPL.Id = 0;
                _context.TrainingCourseCertificateRPL.Add(trainingCertificateRPL);
            }
            else
            {
                var traininglocationToUpdate = _context.TrainingCourseCertificateRPL.SingleOrDefault(x => x.Id == trainingCertificateRPL.Id);
                if (traininglocationToUpdate != null)
                {
                    traininglocationToUpdate.TrainingCourseCertificateId = trainingCertificateRPL.TrainingCourseCertificateId;
                    traininglocationToUpdate.TrainingPracticalLocationId = trainingCertificateRPL.TrainingPracticalLocationId;
                    traininglocationToUpdate.AssessmentStartDate = trainingCertificateRPL.AssessmentStartDate;
                    traininglocationToUpdate.AssessmentEndDate = trainingCertificateRPL.AssessmentEndDate;
                    traininglocationToUpdate.TrainingInstructorId = trainingCertificateRPL.TrainingInstructorId;
                    traininglocationToUpdate.GuardId = trainingCertificateRPL.GuardId;
                    traininglocationToUpdate.isDeleted = trainingCertificateRPL.isDeleted;
                    traininglocationToUpdate.FileName = trainingCertificateRPL.FileName;
                    traininglocationToUpdate.TrainingTheoryLocationId = trainingCertificateRPL.TrainingTheoryLocationId;

                }
            }
            _context.SaveChanges();
        }

        public List<SelectListItem> GetClassRommLocation(bool withoutSelect = true)
        {
            var items = new List<SelectListItem>();

            var trainingList = GetTrainingLocation();
            foreach (var item in trainingList)
            {
                if (item.Id == 1)
                {
                    items.Add(new SelectListItem(item.Id.ToString(), item.Location));
                }

            }
            return items;
        }

        public void DeleteTrainingCourseCertificateRPL(int id)
        {

            var traininglocationToUpdate = _context.TrainingCourseCertificateRPL.SingleOrDefault(x => x.TrainingCourseCertificateId == id);
            if (traininglocationToUpdate != null)
            {

                traininglocationToUpdate.isDeleted = true;

            }

            _context.SaveChanges();

        }


        public List<DuressAppField> GetDuressAppFields(int typeId, int? siteid = 0)
        {
            try
            {
                if (typeId == 2)
                {
                    if (siteid.HasValue && siteid > 0)
                    {
                        var _profileId = _context.DuressSettings.Where(x => x.ClientSiteId == siteid).Select(x => x.LogProfileId).FirstOrDefault();
                        if (_profileId.HasValue && _profileId > 0)
                        {
                            return _context.DuressAppField.Where(x => x.TypeId == typeId && x.ProfileId == _profileId).ToList();
                        }
                    }
                    var _defaultProfileId = _context.MobileLogActivityProfile
                        .Where(x => x.IsDefault == true)?
                        .Select(x => x.Id)?
                        .FirstOrDefault() ?? 0;
                    return _context.DuressAppField.Where(x => x.TypeId == typeId && x.ProfileId == _defaultProfileId).ToList();
                }

                return _context.DuressAppField.Where(x => x.TypeId == typeId).ToList();
            }
            catch (Exception ex)
            {
                // Log the exception (Assuming you have logging in place)
                Console.WriteLine($"Error fetching DuressAppFields: {ex.Message}");
                return new List<DuressAppField>(); // Return an empty list on failure
            }
        }

        public List<ActivityModelDTO> GetActivityModels()
        {
            return (from p in _context.DuressSettings.AsNoTracking()
                    join f in _context.DuressAppField.AsNoTracking()
                        on p.LogProfileId equals f.ProfileId
                    where f.TypeId == 2
                    select new ActivityModelDTO
                    {
                        Id = f.Id,
                        ClienSiteId = p.ClientSiteId,
                        Name = f.Name,
                        Label = f.Label
                    })
                    .GroupBy(x => new { x.Id, x.ClienSiteId })
                    .Select(g => g.First())
                    .ToList();
        }

        public void DeleteGuardCourseByAdmin(int Id)
        {

            var guardtraining = _context.GuardTrainingAndAssessment.SingleOrDefault(x => x.Id == Id);
            if (guardtraining == null)
                throw new InvalidOperationException();

            _context.Remove(guardtraining);
            _context.SaveChanges();




        }
        public List<GuardRCLoginDetail> GetGuardRCLoginDetails()
        {
            DateTime cutoff = DateTime.Now.AddHours(-72);

            var recentLogins = _context.LoginUserRCHistory
                .Where(x => x.LoginTime >= cutoff)
                .ToList();

            var guardIds = recentLogins.Select(x => x.GuardId).Distinct().ToList();

            var guards = _context.Guards
                .Where(g => guardIds.Contains(g.Id))
                .ToList();

            var guardDetails = guards.Select(guard => new GuardRCLoginDetail
            {
                GuardName = guard.Name,
                License = guard.SecurityNo,
                Logins = recentLogins
                    .Where(login => login.GuardId == guard.Id)
                    .GroupBy(login => login.LoginTime.Value.Date) // Group by date only
        .Select(g => g.OrderByDescending(l => l.LoginTime).First())
                    .ToList()
            }).ToList();

            return guardDetails;
        }
        public int SaveRCActionListMessages(RCActionListMessages rcActionListMessages)
        {

            if (rcActionListMessages.Id == 0)
            {
                rcActionListMessages.Id = 0;

                _context.RCActionListMessages.Add(rcActionListMessages);
            }
            else
            {
                var rcMessagesToUpdate = _context.RCActionListMessages.SingleOrDefault(x => x.Id == rcActionListMessages.Id);
                if (rcMessagesToUpdate == null)
                    throw new InvalidOperationException();

                rcMessagesToUpdate.Notifications = rcActionListMessages.Notifications;
                rcMessagesToUpdate.messagetime = rcActionListMessages.messagetime;
                rcMessagesToUpdate.Endmessagetime = rcActionListMessages.Endmessagetime;
                rcMessagesToUpdate.Radiofrequencystatus = rcActionListMessages.Radiofrequencystatus;
            }


            _context.SaveChanges();




            return rcActionListMessages.Id;
        }
        public void SaveRCActionListMessagesClientSites(int id, int[] clientsiteids)
        {


            RCActionListMessagesClientsites rcActionListMessagesClientsites = new RCActionListMessagesClientsites();
            foreach (var item in clientsiteids)
            {
                rcActionListMessagesClientsites.Id = 0;
                rcActionListMessagesClientsites.RCActionListMessagesId = id;
                rcActionListMessagesClientsites.ClientSiteId = item;
                rcActionListMessagesClientsites.IsDeleted = false;
                _context.RCActionListMessagesClientsites.Add(rcActionListMessagesClientsites);
                _context.SaveChanges();
            }

        }
        public void SaveRCActionListMessagesGuardLogs(RCActionListMessagesGuardLogs objGuardLogs)

        {


            if (objGuardLogs.Id == 0)
            {
                //_context.RCActionListMessagesGuardLogs.Add(objGuardLogs);
                _context.RCActionListMessagesGuardLogs.Add(new RCActionListMessagesGuardLogs()
                {

                    EventDateTime = DateTime.Now,

                    EventDateTimeLocal = objGuardLogs.EventDateTimeLocal,
                    EventDateTimeLocalWithOffset = objGuardLogs.EventDateTimeLocalWithOffset,
                    EventDateTimeZone = objGuardLogs.EventDateTimeZone,
                    EventDateTimeZoneShort = objGuardLogs.EventDateTimeZoneShort,
                    EventDateTimeUtcOffsetMinute = objGuardLogs.EventDateTimeUtcOffsetMinute,

                    GuardId = objGuardLogs.GuardId,
                    RCActionListMessagesId = objGuardLogs.RCActionListMessagesId,
                    IsDeleted = false

                });
            }
            _context.SaveChanges();


        }

        public List<RCActionListMessages> GetRCActionListMessages()
        {
            var list = _context.RCActionListMessages.Where(x => x.IsDeleted == false).ToList();
            return list;
        }
        public List<RCActionListMessagesClientsites> GetRCActionListMessagesClientsites()
        {
            var list = _context.RCActionListMessagesClientsites.Where(x => x.IsDeleted == false).ToList();
            return list;
        }
        public List<RCActionListMessagesGuardLogs> GetRCActionListMessagesGuardLogs()
        {
            var list = _context.RCActionListMessagesGuardLogs.Where(x => x.IsDeleted == false).ToList();
            return list;
        }
        public void UpdateRCActionListMessagesClientSites(int id)
        {


            var rcActionListMessagesClientsites = _context.RCActionListMessagesClientsites.SingleOrDefault(x => x.Id == id);

            rcActionListMessagesClientsites.IsDeleted = true;
            _context.SaveChanges();


        }

        public void UpdateRCActionListMessages(int id)
        {


            var rcActionListMessages = _context.RCActionListMessages.SingleOrDefault(x => x.Id == id);

            rcActionListMessages.IsDeleted = true;
            _context.SaveChanges();


        }
        public List<ClientSiteLogBook> GetClientSiteLogBooks(int clientsiteId, LogBookType type, DateTime logbookDate)
        {
            var lbid = _context.ClientSiteLogBooks.Where(z => z.ClientSiteId == clientsiteId && z.Type == type && z.Date == logbookDate).ToList();
            return lbid;
        }



        public List<FeedbackTemplateViewModel> GetFeedbackTemplates()
        {
            var result = _context.FeedbackTemplates
       .Where(x => x.DeleteStatus == 0)
       .OrderBy(x => x.Name)
       .GroupJoin(
           _context.FeedbackType,
           template => template.Type,
           type => type.Id,
           (template, typeGroup) => new { template, typeGroup }
       )
       .SelectMany(
           tg => tg.typeGroup.DefaultIfEmpty(),
           (tg, type) => new FeedbackTemplateViewModel
           {
               TemplateId = tg.template.Id,
               TemplateName = tg.template.Name,
               Text = tg.template.Text,
               Type = tg.template.Type,
               FeedbackTypeName = type != null ? type.Name : null,
               BackgroundColour = tg.template.BackgroundColour,
               TextColor = tg.template.TextColor,
               DeleteStatus = tg.template.DeleteStatus,
               SendtoRC = tg.template.SendtoRC
           }
       )
       .ToList();
            return result;
        }
        public List<string> GetDocketSerialNumbers(string irStart = null)
        {
            return _context.KeyVehicleLogDocketHistory
                .Where(z => string.IsNullOrEmpty(irStart) ||
                            (!string.IsNullOrEmpty(z.DocketSerialNo) &&
                                z.DocketSerialNo.Contains(irStart)))
                .Select(z => z.DocketSerialNo)
                .Distinct()
                .OrderBy(z => z)
                .ToList();
        }

        public MobileLogActivityProfile SaveLogActivityProfile(string profileName, out string msg)
        {
            var _existing = _context.MobileLogActivityProfile.FirstOrDefault(x => x.ProfileName.ToLower() == profileName.ToLower());
            if (_existing != null)
            {
                msg = "Profile name already exists.";
                return new MobileLogActivityProfile(); // Profile name already exists
            }
            var newProfile = new MobileLogActivityProfile
            {
                ProfileName = profileName,
                IsDefault = false
            };
            _context.MobileLogActivityProfile.Add(newProfile);
            _context.SaveChanges();
            msg = "Profile created successfully.";
            return newProfile; // Return the newly created profile
        }

        public List<MobileLogActivityProfile> GetMobileLogActivityProfiles()
        {
            return _context.MobileLogActivityProfile.ToList();
        }

        public MobileLogActivityProfile UpdateLogActivityProfile(MobileLogActivityProfile _profile, out string msg)
        {
            var _existing = _context.MobileLogActivityProfile.FirstOrDefault(x => x.ProfileName.ToLower() == _profile.ProfileName.ToLower() && x.Id != _profile.Id);
            if (_existing != null)
            {
                msg = "Profile name already exists.";
                return new MobileLogActivityProfile(); // Profile name already exists
            }
            _existing = _context.MobileLogActivityProfile.FirstOrDefault(x => x.Id == _profile.Id);
            _existing.ProfileName = _profile.ProfileName;
            _context.SaveChanges();
            msg = "Profile updated successfully.";
            return _existing; // Return the updated profile
        }

        public bool DeleteLogActivityProfile(int profileId, out string msg)
        {
            var _existing = _context.MobileLogActivityProfile.FirstOrDefault(x => x.Id == profileId);
            if (_existing == null)
            {
                msg = "Profile not found.";
                return false; // Profile not found
            }
            else
            {
                if (_existing.IsDefault)
                {
                    msg = "Default profile cannot be deleted.";
                    return false; // Default profile cannot be deleted
                }
            }
            var linkedrecords = _context.DuressAppField.Where(x => x.ProfileId == profileId).ToList();
            if (linkedrecords.Any())
            {
                msg = "Profile cannot be deleted as it is linked to existing records.";
                return false; // Profile cannot be deleted due to linked records
            }

            _context.MobileLogActivityProfile.Remove(_existing);
            _context.SaveChanges();
            msg = "Profile deleted successfully.";
            return true;
        }
        public bool HasMessageBeenSentToday(int messageId, DateTime date)
        {
            return _context.RCActionListMessagesDailyLog
                .Any(x => x.RCActionListMessagesId == messageId && x.SentDate == date.Date);
        }

        public void MarkMessageSentToday(int messageId, DateTime date)
        {
            _context.RCActionListMessagesDailyLog.Add(new RCActionListMessagesDailyLog
            {
                RCActionListMessagesId = messageId,
                SentDate = date.Date
            });
            _context.SaveChanges();
        }


        //public int SaveGuardLogandReturnId(GuardLog guardLog)
        //{
        //    if (guardLog.Id == 0)
        //    {
        //        var newGuardLog = new GuardLog()
        //        {
        //            ClientSiteLogBookId = guardLog.ClientSiteLogBookId,
        //            EventDateTime = guardLog.EventDateTime,
        //            Notes = guardLog.Notes,
        //            GuardLoginId = guardLog.GuardLoginId,
        //            IsSystemEntry = guardLog.IsSystemEntry,
        //            IrEntryType = guardLog.IrEntryType,
        //            RcPushMessageId = guardLog.RcPushMessageId,
        //            EventDateTimeLocal = guardLog.EventDateTimeLocal,
        //            EventDateTimeLocalWithOffset = guardLog.EventDateTimeLocalWithOffset,
        //            EventDateTimeZone = guardLog.EventDateTimeZone,
        //            EventDateTimeZoneShort = guardLog.EventDateTimeZoneShort,
        //            EventDateTimeUtcOffsetMinute = guardLog.EventDateTimeUtcOffsetMinute,
        //            PlayNotificationSound = guardLog.PlayNotificationSound,
        //            GpsCoordinates = guardLog.GpsCoordinates,
        //            IsIRReportTypeEntry = guardLog.IsIRReportTypeEntry,
        //            RcLogbookStamp = guardLog.RcLogbookStamp,
        //            EventType = guardLog.EventType
        //        };

        //        _context.GuardLogs.Add(newGuardLog);
        //        _context.SaveChanges();

        //        return newGuardLog.Id;
        //    }
        //    else
        //    {
        //        var guardLogToUpdate = _context.GuardLogs.SingleOrDefault(x => x.Id == guardLog.Id);
        //        if (guardLogToUpdate == null)
        //            throw new InvalidOperationException();

        //        guardLogToUpdate.Notes = guardLog.Notes;
        //        _context.SaveChanges();

        //        return guardLogToUpdate.Id; // return updated Id
        //    }
        //}
        public void DeleteRCActionListMessagesClientSites(int id)
        {


            var rcActionListMessagesClientsites = _context.RCActionListMessagesClientsites.Where(x => x.RCActionListMessagesId == id);
            foreach (var item in rcActionListMessagesClientsites)
            {
                item.IsDeleted = true;
                _context.SaveChanges();
            }



        }
        public void DeleteRCActionListMessages(int id)
        {


            var rcActionListMessagesClientsites = _context.RCActionListMessages.Where(x => x.Id == id).FirstOrDefault();

            rcActionListMessagesClientsites.IsDeleted = true;

            _context.SaveChanges();


        }

        public List<ClientSiteSmartWandTagsHitLog> GetGuardLogsWithWandStrikes(PatrolRequest patrolRequest, bool excludeSystemLogs)

        {




            var data = _context.ClientSiteSmartWandTagsHitLogs
    .Where(z =>
         (patrolRequest.ClientTypes == null
             || patrolRequest.ClientTypes.Contains(z.LoggedInClientSite.ClientType.Name)) &&
         (patrolRequest.ClientSites == null
             || patrolRequest.ClientSites.Contains(z.LoggedInClientSite.Name))
             &&
         z.HitUtcDateTime.Date >= patrolRequest.FromDate.Date
             && z.HitUtcDateTime.Date <= patrolRequest.ToDate.Date
     //&&
     //(!excludeSystemLogs
     //    || ( (!z.IsSystemEntry || z.IrEntryType.HasValue)))
     //    &&
     //(z.WAND_TAG_ENTRY_TYPE != ScanningType.Normal)
     //(z.WAND_TAG_ENTRY_TYPE == (ScanningType)1 || z.WAND_TAG_ENTRY_TYPE == (ScanningType)2)
     )
    .Include(z => z.LoggedInClientSite)
    .Include(z => z.LoggedInClientSite.ClientType)
  .Include(z => z.LoggedInGuard)
    .ToList();

            //var returnData = data.OrderBy(z => z.HitUtcDateTime.HasValue ? z.EventDateTimeLocal : z.EventDateTime)
            //    .ThenBy(z => z.Id)
            //    .ToList();

            // A scan sent twice by the app is two hit-log rows; count it once.
            return DuplicateRecordFilter.RemoveDuplicateTagHits(data);
        }



        public List<SiteTagStatus> GetSiteTagStatus(int clientId)
        {
            try
            {
                return _context.Set<SiteTagStatus>()
                    .FromSqlRaw("EXEC MobileAppSp_GetSiteTagStatus @ClientId = {0}", clientId)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching site tag status: {ex.Message}");
                return new List<SiteTagStatus>();
            }
        }


        public async Task<List<GuardLogDto>> GetSiteLogAsync(int clientsiteId, int lastLogId = 0)
        {
            try
            {
                var rawData = await _context.Set<GuardLogRawProjection>()
                    .FromSqlRaw("EXEC sp_GetSiteLog @ClientSiteId={0}, @LastLogId={1}",
                                clientsiteId, lastLogId)
                    .ToListAsync();

                return ToSiteLogDtos(rawData);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching site log: {ex.Message}");
                return new List<GuardLogDto>();
            }
        }

        /// <summary>
        /// One page of the mobile logbook (sp_GetSiteLogPage): the newest <paramref name="pageSize"/>
        /// entries, the next ones after <paramref name="beforeLogId"/> as the guard scrolls, or
        /// exactly <paramref name="logIds"/> for a live update. Same rows and mapping as
        /// <see cref="GetSiteLogAsync"/>. Unlike it, a failure is thrown, not swallowed - an
        /// empty page means "nothing (more)", so it must never also mean "the query failed".
        /// </summary>
        public async Task<List<GuardLogDto>> GetSiteLogPageAsync(int clientsiteId, int beforeLogId, int pageSize, IReadOnlyCollection<int> logIds = null)
        {
            // Built from integers only, so the procedure's XML split never sees markup.
            var ids = logIds == null ? null : string.Join(",", logIds);

            var rawData = await _context.Set<GuardLogRawProjection>()
                .FromSqlRaw("EXEC sp_GetSiteLogPage @ClientSiteId, @BeforeLogId, @PageSize, @LogIds",
                            new SqlParameter("@ClientSiteId", clientsiteId),
                            new SqlParameter("@BeforeLogId", beforeLogId),
                            new SqlParameter("@PageSize", pageSize),
                            new SqlParameter("@LogIds", System.Data.SqlDbType.NVarChar, -1) { Value = (object)ids ?? DBNull.Value })
                .ToListAsync();

            return ToSiteLogDtos(rawData);
        }

        private static List<GuardLogDto> ToSiteLogDtos(List<GuardLogRawProjection> rawData)
        {
                var groupedResult = rawData
                    .GroupBy(r => r.Id)
                    .Select(g =>
                    {
                        var first = g.First();
                        var notes = first.Notes ?? "";

                        // 25% images
                        var twentyFiveFiles = g
                            .Where(x => x.IsTwentyfivePercentfile == true && !string.IsNullOrEmpty(x.ImagePath))
                            .Select(x => x.ImagePath)
                            .Distinct()
                            .ToList();

                        // Rear images
                        var rearFiles = g
                            .Where(x => x.IsRearfile == true && !string.IsNullOrEmpty(x.ImagePath))
                            .Select(x => x.ImagePath)
                            .Distinct()
                            .ToList();

                        // ✅ Use <br/> (not </br>) - correct HTML line break
                        foreach (var img in g.Where(x => x.IsRearfile == true && !string.IsNullOrEmpty(x.ImagePath)))
                        {
                            var filename = Path.GetFileName(img.ImagePath);
                            notes += $"<br/>See attached file <a href=\"{img.ImagePath}\" target=\"_blank\">{filename}</a>";
                        }

                        return new GuardLogDto
                        {
                            Id = first.Id,
                            EventDateTime = first.EventDateTime ?? DateTime.MinValue,
                            EventDateTimeLocal = first.EventDateTimeLocal ?? "N/A",
                            EventDateTimeZoneShort = first.EventDateTimeZoneShort ?? "",
                            Notes = notes,

                            GuardInitials = first.GuardInitials ?? "N/A",
                            IrEntryType = first.IrEntryType ?? 0,
                            IsSystemEntry = first.IsSystemEntry ?? false,
                            rcPushMessageId = first.RcPushMessageId,
                            GuardId = first.GuardId,

                            // Clickable image URLs
                            ImageUrls = twentyFiveFiles,
                            RearFileUrls = rearFiles
                        };
                    })
                    .ToList();

                return groupedResult;
        }







        public List<SiteTagStatusPending> GetTagStatusPending(int clientId)
        {
            try
            {
                return _context.Set<SiteTagStatusPending>()
                    .FromSqlRaw("EXEC GetMissingTagRoundsToday @ClientId = {0}", clientId)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching site tag status: {ex.Message}");
                return new List<SiteTagStatusPending>();
            }
        }

        public List<SiteTagStatusPendingNew> GetTagStatusPendingForSpecificGuard(int clientId, int guardId)
        {
            try
            {
                return _context.Set<SiteTagStatusPendingNew>()
                    .FromSqlRaw("EXEC Sp_GetGuardTagScanSummary @ClientId = {0}, @GuardId = {1}", clientId, guardId)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching site tag status: {ex.Message}");
                return new List<SiteTagStatusPendingNew>();
            }
        }
        public void SaveDocketHistory(KeyVehicleLogDocketHistory _KeyVehicleLogDocketHistory)
        {
            if (_KeyVehicleLogDocketHistory == null)
                throw new ArgumentNullException();
            if (_KeyVehicleLogDocketHistory.Id == 0)
            {
                _context.KeyVehicleLogDocketHistory.Add(_KeyVehicleLogDocketHistory);
            }
            else
            {
                var dockets = _context.KeyVehicleLogDocketHistory.Where(x => x.Id == _KeyVehicleLogDocketHistory.Id).FirstOrDefault();
                dockets.FileName = _KeyVehicleLogDocketHistory.FileName;
                dockets.DocketSerialNo = _KeyVehicleLogDocketHistory.DocketSerialNo;
                dockets.DocketReason = _KeyVehicleLogDocketHistory.DocketReason;
            }

            _context.SaveChanges();
        }

        public List<KeyVehicleLogDocketHistory> GetKeyVehicleLogsWithDockets(int[] clientSiteIds, DateTime logFromDate, DateTime logToDate)
        {
            var results = _context.KeyVehicleLogDocketHistory
               .Where(z => clientSiteIds.Contains(z.KeyVehicleLog.ClientSiteLogBook.ClientSiteId) && z.KeyVehicleLog.ClientSiteLogBook.Type == LogBookType.VehicleAndKeyLog
                            && z.KeyVehicleLog.EntryTime >= logFromDate && z.KeyVehicleLog.EntryTime < logToDate.AddDays(1))
               .Include(z => z.KeyVehicleLog)
               .Include(z => z.KeyVehicleLog.GuardLogin.Guard)
               .Include(x => x.KeyVehicleLog.ClientSiteLocation)
               .Include(x => x.KeyVehicleLog.ClientSitePoc);

            results.Include(x => x.KeyVehicleLog.ClientSiteLogBook)
               .ThenInclude(z => z.ClientSite)
               .Load();

            return results.OrderBy(z => z.KeyVehicleLog.EntryTime).ToList();
        }
        public List<KeyVehicleLogDocketHistory> GetKeyVehicleLogsDocketsHistory(int keyvehiclelogid)
        {
            var results = _context.KeyVehicleLogDocketHistory.Where(x => x.KeyVehicleLogId == keyvehiclelogid).ToList();
            return results;
        }
        public int GetLatestQuestionNumber(int hrsettingsId, int tqnumberId)
        {
            var questionIds = _context.TrainingTestQuestions.Where(x => x.HRSettingsId == hrsettingsId && x.TQNumberId == tqnumberId)
                          .Select(q => q.QuestionNoId);

            var missingIds = _context.TrainingTestQuestionNumbers
                          .Where(t => !questionIds.Contains(t.Id))
                          .Select(t => t.Id)
                          .ToList();




            return missingIds.FirstOrDefault();
        }

        public async Task SavePcarSaveVisitTimeAsync(PcarRouteDailyVisits dailyVisit)
        {
            if (dailyVisit == null)
                throw new ArgumentNullException(nameof(dailyVisit));

            _context.PcarRouteDailyVisits.Add(dailyVisit);
            await _context.SaveChangesAsync();
        }


        public List<MobileCrowdControlReportData> GetMobileCrowdControlLogs(int clientSiteId, int logBookId, DateTime logFromDate, DateTime logToDate)
        {
            var _allGuards = _context.Guards.AsNoTracking().ToList();
            var _guardCombinedData = _context.ClientSiteMobileCrowdControlGuardsHistory
                                        .AsNoTracking()
                                        .Where(z => z.ClientSiteId == clientSiteId
                                                    && z.CrowdControlDate.HasValue
                                                    && z.CrowdControlDate.Value >= logFromDate
                                                    && z.CrowdControlDate.Value <= logToDate
                                                    && z.BadgeNo != 0)
                                        .Select(z => new
                                        {
                                            z.GuardId,
                                            CrowdControlDate = z.CrowdControlDate.Value,
                                            z.BadgeNo,
                                            z.Pcount
                                        })
                                    .Concat(
                                        _context.ClientSiteMobileCrowdControlGuards
                                            .AsNoTracking()
                                            .Where(z => z.ClientSiteId == clientSiteId
                                                        && z.CrowdControlDate.HasValue
                                                        && z.CrowdControlDate.Value >= logFromDate
                                                        && z.CrowdControlDate.Value <= logToDate
                                                        && z.BadgeNo != 0)
                                            .Select(z => new
                                            {
                                                z.GuardId,
                                                CrowdControlDate = z.CrowdControlDate.Value,
                                                z.BadgeNo,
                                                z.Pcount
                                            })
                                    )
                                    .GroupBy(x => new
                                    {
                                        x.GuardId,
                                        x.BadgeNo,
                                        x.CrowdControlDate
                                    })
                                    .Select(g => new
                                    {
                                        GuardId = g.Key.GuardId,
                                        CrowdControlDate = g.Key.CrowdControlDate,
                                        BadgeNo = g.Key.BadgeNo,
                                        TotalPcount = g.Sum(x => x.Pcount)
                                    })
                                    .ToList();


            var _totalCountCombinedData = _context.ClientSiteMobileCrowdControlHistory
                                        .AsNoTracking()
                                        .Where(z => z.ClientSiteId == clientSiteId
                                                    && z.CrowdControlDate.HasValue
                                                    && z.CrowdControlDate.Value >= logFromDate
                                                    && z.CrowdControlDate.Value <= logToDate)
                                        .Select(z => new
                                        {
                                            CrowdControlDate = z.CrowdControlDate.Value,
                                            z.Tcount
                                        })
                                    .Concat(
                                        _context.ClientSiteMobileCrowdControl
                                            .AsNoTracking()
                                            .Where(z => z.ClientSiteId == clientSiteId
                                                        && z.CrowdControlDate.HasValue
                                                        && z.CrowdControlDate.Value >= logFromDate
                                                        && z.CrowdControlDate.Value <= logToDate)
                                            .Select(z => new
                                            {
                                                CrowdControlDate = z.CrowdControlDate.Value,
                                                z.Tcount
                                            })
                                    )
                                    .GroupBy(x => new
                                    {
                                        x.CrowdControlDate
                                    })
                                    .Select(g => new
                                    {
                                        CrowdControlDate = g.Key.CrowdControlDate,
                                        TotalPcount = g.Sum(x => x.Tcount)
                                    })
                                    .ToList();


            List<MobileCrowdControlReportData> mobileCrowdControlReportData = new List<MobileCrowdControlReportData>();

            if (_guardCombinedData.Any())
            {
                foreach (var guardData in _guardCombinedData)
                {
                    var _guard = _allGuards.Where(z => z.Id == guardData.GuardId).FirstOrDefault();
                    mobileCrowdControlReportData.Add(new MobileCrowdControlReportData
                    {
                        ClientSiteId = clientSiteId,
                        ClientSiteLogBookId = logBookId,
                        ColHeaderName = $"CC No. {guardData.BadgeNo}",
                        CrowdControlDate = guardData.CrowdControlDate,
                        CellValue = _guard.Initial
                    });
                }

                mobileCrowdControlReportData = mobileCrowdControlReportData.OrderBy(z => z.CrowdControlDate).ThenBy(z => z.ColHeaderName).ToList();

                foreach (var crowdTotalCount in _totalCountCombinedData.OrderBy(x => x.CrowdControlDate))
                {
                    mobileCrowdControlReportData.Add(new MobileCrowdControlReportData
                    {
                        ClientSiteId = clientSiteId,
                        ClientSiteLogBookId = logBookId,
                        ColHeaderName = $"Head Count",
                        CrowdControlDate = crowdTotalCount.CrowdControlDate,
                        CellValue = $"{crowdTotalCount.TotalPcount}"
                    });
                }
            }

            return mobileCrowdControlReportData;
        }
        public List<GuardLog> GetGuardLogswithClientSiteIds(int[] clientSiteIds, DateTime logDate)
        {
            var result = new List<GuardLog>();


            if (clientSiteIds != null)
            {
                //var clientSiteLogBook = _context.ClientSiteLogBooks.Where(x => x.ClientSiteId == clientSiteId && x.Date == DateTime.Now.Date).Select(x => x.Id).ToList();
                var clientSiteLogBook = _context.ClientSiteLogBooks.Where(x => clientSiteIds.Contains(x.ClientSiteId) && x.Date == logDate.Date).Select(x => x.Id).ToList();
                if (clientSiteLogBook.Count != 0)
                {

                    result = _context.GuardLogs
                      .Where(z => clientSiteLogBook.Contains(z.ClientSiteLogBookId))
                      .Include(z => z.ClientSiteLogBook)
                      .Include(z => z.GuardLogin.Guard)
                      .OrderBy(z => z.Id)
                      .ThenBy(z => z.EventDateTime)
                      .ToList();

                }
            }
            else
            {
                return result;
            }



            return result;
        }

        public bool SaveOfflineFileRecordError(OfflineFilesRecordsNotSynced _offlineFilesRecordsNotSynced)
        {
            try
            {
                _context.OfflineFilesRecordsNotSynced.Add(_offlineFilesRecordsNotSynced);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }
        public bool SaveOfflinePostActivityLogDataError(PostActivityRequestLocalCacheOfflineNotSynced _offlineRecordNotSynced)
        {
            try
            {
                _context.PostActivityRequestLocalCacheOfflineNotSynced.Add(_offlineRecordNotSynced);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }

        public bool SaveOfflinePatrolCarLogDataError(PatrolCarLogRequestLocalCacheOfflineNotSynced _offlineRecordNotSynced)
        {
            try
            {
                _context.PatrolCarLogRequestLocalCacheOfflineNotSynced.Add(_offlineRecordNotSynced);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }
        public bool SaveSyncOfflineCustomFieldLogDataError(CustomFieldLogRequestHeadLocalCacheOfflineNotSynced _offlineRecordNotSynced)
        {
            try
            {
                _context.CustomFieldLogRequestHeadLocalCacheOfflineNotSynced.Add(_offlineRecordNotSynced);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }

        public bool SaveSyncIrOfflineCacheNotSyncedDataError(irOfflineCacheNotSynced _offlineRecordNotSynced)
        {
            try
            {
                _context.irOfflineCacheNotSynced.Add(_offlineRecordNotSynced);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }

        public bool SaveSyncIrOfflineFilesAttachmentsCacheNotSyncedDataError(irOfflineFilesAttachmentsCacheNotSynced _offlineRecordNotSynced)
        {
            try
            {
                _context.irOfflineFilesAttachmentsCacheNotSynced.Add(_offlineRecordNotSynced);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }
        //p7-137--pax-start
        public void SaveKeyVehicleLogPax(KeyVehicleLogPax keyVehicleLogPax)
        {
            try
            {

                if (keyVehicleLogPax.Id == 0)
                {

                    _context.KeyVehicleLogsPax.Add(keyVehicleLogPax);
                    _context.SaveChanges();



                }
                else
                {
                    var keyVehicleLogPaxToUpdate = _context.KeyVehicleLogsPax.SingleOrDefault(x => x.Id == keyVehicleLogPax.Id);

                    keyVehicleLogPaxToUpdate.KeyVehicleLogId = keyVehicleLogPax.KeyVehicleLogId;


                    keyVehicleLogPaxToUpdate.PersonType = keyVehicleLogPax.PersonType;

                    keyVehicleLogPaxToUpdate.PersonName = keyVehicleLogPax.PersonName;
                    keyVehicleLogPaxToUpdate.MobileNumber = keyVehicleLogPax.MobileNumber;




                    _context.SaveChanges();
                }

            }
            catch (Exception ex)
            {


            }

        }
        public List<KeyVehicleLogPax> GetKeyVehicleLogPaxs()
        {
            return _context.KeyVehicleLogsPax
                .OrderBy(x => x.KeyVehicleLogId)
                .ThenBy(x => x.PersonName)
                .ToList();
        }
        //p7-137--pax-end
        public void DeleteKeyVehicleLogPax(int id)
        {
            var keyVehicleLogPaxToDelete = _context.KeyVehicleLogsPax.SingleOrDefault(i => i.Id == id);
            if (keyVehicleLogPaxToDelete != null)
            {
                _context.Remove(keyVehicleLogPaxToDelete);
                _context.SaveChanges();
            }
        }
        public List<SiteTagStatusPendingNew> GetTagStatusPendingForSpecificClientSite(int clientId, DateTime fromDate, DateTime ToDate)
        {
            try
            {
                var tags = _context.Set<SiteTagStatusPendingNew>()
                    .FromSqlRaw("EXEC Sp_GetClientSiteTagScanSummary @ClientId = {0}, @FromDate = {1}, @ToDate = {2}", clientId, fromDate, ToDate)
                    .ToList();

                // Append (Bypass) manually if the tag is marked as FqBypass in the database
                var bypassTags = _context.ClientSiteSmartWandTags
                    .Where(t => t.ClientSiteId == clientId && t.FqBypass && !t.IsDeleted && t.LabelDescription != null)
                    .Select(t => t.LabelDescription.Trim().ToLower())
                    .ToList();

                foreach (var tag in tags)
                {
                    if (tag.LabelDescription != null)
                    {
                        var rawLabel = tag.LabelDescription.Trim().ToLower();
                        if (bypassTags.Contains(rawLabel) && !tag.LabelDescription.Contains("(Bypass)", StringComparison.OrdinalIgnoreCase))
                        {
                            tag.LabelDescription = tag.LabelDescription + " (Bypass)";
                        }
                    }
                }

                return tags;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching site tag status: {ex.Message}");
                return new List<SiteTagStatusPendingNew>();
            }
        }

        // FQ eligibility: the site must have wand tag POINTS configured, not merely a SmartWand
        // device assigned. Bypass tags are not required tags, so a site whose only tags are
        // FqBypass does not qualify.
        public bool HasRequiredWandTags(int clientSiteId)
        {
            return _context.ClientSiteSmartWandTags
                .Any(t => t.ClientSiteId == clientSiteId && !t.IsDeleted && !t.FqBypass);
        }

        // Single definition of "RC specified control room" for the FQ display, shared by the
        // page render decision and the ajax refresh so they can never disagree.
        public bool IsRcControlRoomSite(int clientSiteId)
        {
            return _context.RadioCheckLogbookSiteDetails.Any(x => x.ClientSiteId == clientSiteId);
        }

        public object GetClientSiteFrequencyData(int clientSiteId)
        {
            var weekOfToday = DateTime.Now.DayOfWeek;
            var kpisettingsday = _context.ClientSiteDayKpiSettings
                .Include(x => x.ClientSiteKpiSetting)
                .Where(x => x.WeekDay == weekOfToday && x.ClientSiteKpiSetting.ClientSiteId == clientSiteId)
                .FirstOrDefault();

            string patrolFq = "0 PD&nbsp;&nbsp;&nbsp;&nbsp | &nbsp;&nbsp;&nbsp;&nbsp";
            if (kpisettingsday != null && kpisettingsday.NoOfPatrols != null)
            {
                patrolFq = $"{kpisettingsday.NoOfPatrols} P{(kpisettingsday.PatrolFrequency == 1 ? "D" : "H")}&nbsp;&nbsp;&nbsp;&nbsp | &nbsp;&nbsp;&nbsp;&nbsp";
            }

            var tags = GetTagStatusPendingForSpecificClientSite(clientSiteId, DateTime.Now.Date, DateTime.Now.Date.AddDays(1).AddTicks(-1));
            
            int completedRounds = 0;
            var requiredTags = tags.Where(t => t.LabelDescription != null && !t.LabelDescription.Contains("(Bypass)", StringComparison.OrdinalIgnoreCase)).ToList();
            if (requiredTags.Any())
            {
                completedRounds = requiredTags.Min(t => t.TodayScanCount);
            }
            
            return new {
                patrolFqForDayOrHour = patrolFq,
                // "Has wand tags" means the site has REQUIRED wand tag points configured
                // (ClientSiteSmartWandTags, excluding deleted/FqBypass) - the same rule the page
                // uses to decide whether to render the FQ row at all.
                haswandtags = HasRequiredWandTags(clientSiteId) ? 1 : 0,
                completedRounds = completedRounds,
                isControlRoomLogbook = IsRcControlRoomSite(clientSiteId) ? 1 : 0
            };
        }

        public int GetCompletedPatrolRounds(int clientSiteId)
        {
            var tags = GetTagStatusPendingForSpecificClientSite(clientSiteId, DateTime.Now.Date, DateTime.Now.Date.AddDays(1).AddTicks(-1));
            int completedRounds = 0;
            var requiredTags = tags.Where(t => t.LabelDescription != null && !t.LabelDescription.Contains("(Bypass)", StringComparison.OrdinalIgnoreCase)).ToList();
            if (requiredTags.Any())
            {
                completedRounds = requiredTags.Min(t => t.TodayScanCount);
            }
            return completedRounds;
        }

        public bool IsClientSitePatrolFrequencyPerDay(int clientSiteId)
        {
            var weekOfToday = DateTime.Now.DayOfWeek;
            var kpisettingsday = _context.ClientSiteDayKpiSettings
                .Include(x => x.ClientSiteKpiSetting)
                .Where(x => x.WeekDay == weekOfToday && x.ClientSiteKpiSetting.ClientSiteId == clientSiteId)
                .FirstOrDefault();

            // PatrolFrequency == 1 indicates "Per Day"
            if (kpisettingsday != null && kpisettingsday.PatrolFrequency == 1)
            {
                return true;
            }
            return false;
        }

        // Returns the site's configured "X PD" patrol target for today (the "X" in "X PD"), which is unique per site.
        // The FQ milestone message fires when completed rounds reach this target - NOT a fixed number.
        // Returns 0 when the site is not "Per Day" today or no target is configured (so no milestone fires).
        public int GetClientSitePatrolTargetPerDay(int clientSiteId)
        {
            var weekOfToday = DateTime.Now.DayOfWeek;
            var kpisettingsday = _context.ClientSiteDayKpiSettings
                .Include(x => x.ClientSiteKpiSetting)
                .Where(x => x.WeekDay == weekOfToday && x.ClientSiteKpiSetting.ClientSiteId == clientSiteId)
                .FirstOrDefault();

            // PatrolFrequency == 1 indicates "Per Day"; NoOfPatrols is the configured target count.
            if (kpisettingsday != null && kpisettingsday.PatrolFrequency == 1 && kpisettingsday.NoOfPatrols != null)
            {
                return kpisettingsday.NoOfPatrols.Value;
            }
            return 0;
        }

        // Makes the FQ milestone message visible in the Fusion report/grid WITHOUT touching the live Radio Check state.
        // The FQ GuardLog is a system entry with no GuardLoginId, so the Insert_GuardLogs trigger can't resolve the site
        // and never creates a Fusion row. We insert directly into the history table Fusion actually reads from
        // (ClientSiteRadioChecksActivityStatus_History), NOT the base ClientSiteRadioChecksActivityStatus table.
        // Why this is the safe choice:
        //   - The live Radio Check dashboard (sp_GetActiveGuardDetailsForRC) reads the BASE table, not _History, so a
        //     row here can never make a phantom guard show as "active".
        //   - In _History, GuardId is nullable with no FK, so we set GuardId = null -> the Fusion grid renders it as a
        //     system entry ("Admin", no guard initials), matching the logbook.
        //   - LBId links back to the FQ GuardLog, so Fusion picks up IrEntryType.Notification -> the row is yellow.
        public void AddFqMilestoneFusionActivity(int clientSiteId, GuardLog fqGuardLog)
        {
            var siteName = _context.ClientSites.Where(x => x.Id == clientSiteId).Select(x => x.Name).FirstOrDefault();

            _context.ClientSiteRadioChecksActivityStatus_History.Add(new ClientSiteRadioChecksActivityStatus_History()
            {
                ClientSiteId = clientSiteId,
                GuardId = null,               // system entry -> grid shows "Admin"; never hits the RC dashboard
                GuardName = null,
                SiteName = siteName,
                ActivityType = "LB",
                ActivityDescription = "Added New Notes",
                LBId = fqGuardLog.Id,         // link back to the FQ GuardLog -> yellow (IrEntryType.Notification)
                LastLBCreatedTime = fqGuardLog.EventDateTime,
                NotificationCreatedTime = fqGuardLog.EventDateTime,
                Notes = fqGuardLog.Notes,
                LogBookNotes = fqGuardLog.Notes,
                EventDateTime = fqGuardLog.EventDateTime,
                EventDateTimeLocal = fqGuardLog.EventDateTimeLocal,
                EventDateTimeLocalWithOffset = fqGuardLog.EventDateTimeLocalWithOffset,
                EventDateTimeZone = fqGuardLog.EventDateTimeZone,
                EventDateTimeZoneShort = fqGuardLog.EventDateTimeZoneShort,
                EventDateTimeUtcOffsetMinute = fqGuardLog.EventDateTimeUtcOffsetMinute
            });
            _context.SaveChanges();
        }

        public void DeleteOnBoardUsersCourseByAdmin(int Id)
        {

            var guardtraining = _context.OnBoardUsersTrainingAndAssessment.SingleOrDefault(x => x.Id == Id);
            if (guardtraining == null)
                throw new InvalidOperationException();

            _context.Remove(guardtraining);
            _context.SaveChanges();




        }

        public string GetTagScanGpsFromLogBook(int RecordId)
        {
            return _context.GuardLogs.Where(x => x.TagScanHitLogRefId != null && x.TagScanHitLogRefId == RecordId)?.Select(x => x.GpsCoordinates)?.FirstOrDefault() ?? "";

        }
    }



    public class GuardLogRawProjection
    {
        public int Id { get; set; }

        public DateTime? EventDateTime { get; set; } // 
        public string EventDateTimeLocal { get; set; }
        public string EventDateTimeZoneShort { get; set; }

        public string Notes { get; set; }
        public string GuardInitials { get; set; }

        public int? IrEntryType { get; set; } //
        public bool? IsSystemEntry { get; set; } //

        public int? RcPushMessageId { get; set; }
        public int? GuardId { get; set; }

        public string ImagePath { get; set; }
        public bool? IsTwentyfivePercentfile { get; set; }
        public bool? IsRearfile { get; set; }
    }



    public class GuardLogDto
    {
        public int Id { get; set; }
        public DateTime EventDateTime { get; set; }
        public string EventDateTimeLocal { get; set; } // For frontend use
        public string EventDateTimeZoneShort { get; set; } // For frontend use

        public string Notes { get; set; }
        [NotMapped]
        public List<string> ImageUrls { get; set; }
        [NotMapped]
        public List<string> RearFileUrls { get; set; }
        public string GuardInitials { get; set; }
        public int IrEntryType { get; set; }
        public bool IsSystemEntry { get; set; }

        public int? rcPushMessageId { get; set; }
        public int? GuardId { get; set; }
    }

    public class SiteTagStatusPending
    {

        public string LabelDescription { get; set; }   // Tag label / description
        public string TagType { get; set; }            // NFC, BLE, Other
        public int RoundNumber { get; set; }           // Round number
        public int TodayScanCount { get; set; }



    }


    public class SiteTagStatusPendingNew
    {

        public string LabelDescription { get; set; }   // Tag label / description
        public string TagType { get; set; }            // NFC, BLE, Other
        public int RoundNumber { get; set; }           // Round number
        public int TodayScanCount { get; set; }

        public int MyScans { get; set; }
        // How many times scanned today

    }
    public class SiteTagStatus
    {
        public int ClientSiteId { get; set; }
        public int TotalTags { get; set; }
        public int ScannedTags { get; set; }
        public int RemainingTags { get; set; }
        public int CompletedRounds { get; set; }
        public string Tour { get; set; }
    }
    public class FeedbackTemplateViewModel
    {
        public int TemplateId { get; set; }
        public string TemplateName { get; set; }
        public string Text { get; set; }
        public int? Type { get; set; }
        public string FeedbackTypeName { get; set; }
        public string BackgroundColour { get; set; }
        public string TextColor { get; set; }
        public int DeleteStatus { get; set; }
        public bool SendtoRC { get; set; }
    }


}
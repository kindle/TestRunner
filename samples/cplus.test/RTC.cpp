#define WIN32_LEAN_AND_MEAN
#include <Windows.h>
#include <ssl.h>

#include <algorithm>
#include <chrono>
#include <cstdlib>
#include <ctime>
#include <map>
#include <mutex>
#include <sstream>
#include <stdexcept>
#include <vector>

#include "RTC.h"

namespace
{
    constexpr int SitTag = 1;
    constexpr int ProdTag = 2;
    constexpr int DataTimeoutSeconds = 30;
    constexpr int SessionTimeoutSeconds = 60;
    constexpr char FieldSeparator = '\x1c';
    constexpr char RecordSeparator = '\x1e';
    constexpr char UnitSeparator = '\x1f';

    std::mutex& AdsLock()
    {
        static std::mutex lock;
        return lock;
    }

    int ModuleAnchor;

    std::string GetModuleDirectory()
    {
        HMODULE module = nullptr;
        if (!GetModuleHandleExA(
            GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
            reinterpret_cast<LPCSTR>(&ModuleAnchor),
            &module))
        {
            throw std::runtime_error("Unable to locate the C++ test module.");
        }

        char modulePath[MAX_PATH]{};
        DWORD length = GetModuleFileNameA(module, modulePath, MAX_PATH);
        if (length == 0 || length >= MAX_PATH)
        {
            throw std::runtime_error("Unable to determine the C++ test module directory.");
        }

        std::string path(modulePath, length);
        const std::size_t separator = path.find_last_of("\\/");
        return separator == std::string::npos ? "." : path.substr(0, separator);
    }

    class WorkingDirectoryGuard
    {
    public:
        explicit WorkingDirectoryGuard(const std::string& directory)
        {
            const std::string configPath = directory + "\\sslapi.cnf";
            if (GetFileAttributesA(configPath.c_str()) == INVALID_FILE_ATTRIBUTES)
            {
                throw std::runtime_error("SSL route configuration not found: " + configPath);
            }

            const DWORD length = GetCurrentDirectoryA(0, nullptr);
            if (length == 0)
            {
                throw std::runtime_error("Unable to read the current working directory.");
            }

            std::vector<char> currentDirectory(length);
            if (GetCurrentDirectoryA(length, currentDirectory.data()) == 0)
            {
                throw std::runtime_error("Unable to read the current working directory.");
            }
            previousDirectory_ = currentDirectory.data();

            if (!SetCurrentDirectoryA(directory.c_str()))
            {
                throw std::runtime_error("Unable to set the SSL configuration directory to " + directory + ".");
            }
        }

        ~WorkingDirectoryGuard()
        {
            if (!previousDirectory_.empty())
            {
                SetCurrentDirectoryA(previousDirectory_.c_str());
            }
        }

        WorkingDirectoryGuard(const WorkingDirectoryGuard&) = delete;
        WorkingDirectoryGuard& operator=(const WorkingDirectoryGuard&) = delete;

    private:
        std::string previousDirectory_;
    };

    std::map<int, std::string> ParseFields(const char* data, int length)
    {
        std::map<int, std::string> fields;
        if (data == nullptr || length <= 0)
        {
            return fields;
        }

        const std::string payload(data, length);
        const char* current = payload.c_str();
        const char* const end = current + payload.size();

        // The message header (FS...GS...) precedes the first RS-delimited field.
        while (current < end && *current != RecordSeparator)
        {
            ++current;
        }

        while (current < end && *current == RecordSeparator)
        {
            const char* fidStart = ++current;
            char* fidEnd = nullptr;
            const long fid = std::strtol(fidStart, &fidEnd, 10);
            if (fid <= 0 || fidEnd == fidStart || fidEnd >= end || *fidEnd != UnitSeparator)
            {
                break;
            }

            const char* valueStart = fidEnd + 1;
            current = valueStart;
            while (current < end && *current != RecordSeparator && *current != FieldSeparator)
            {
                ++current;
            }
            fields[static_cast<int>(fid)] = std::string(valueStart, current);
        }

        return fields;
    }

    class SslSubscriber
    {
    public:
        explicit SslSubscriber(const std::string& ric, const std::string& clientSuffix = "CCC")
            : ric_(ric)
        {
            WorkingDirectoryGuard workingDirectory(GetModuleDirectory());

            if (sslQueryInterface(SSL_IID_V45, &ssl_, sizeof(ssl_)) < 0)
            {
                throw std::runtime_error("sslQueryInterface(SSL_IID_V45) failed.");
            }

            char computerName[MAX_COMPUTERNAME_LENGTH + 1]{};
            DWORD computerNameLength = ARRAYSIZE(computerName);
            if (!GetComputerNameA(computerName, &computerNameLength))
            {
                throw std::runtime_error("Unable to determine the local computer name for the SSL session.");
            }

            const std::string userName = std::string(computerName) + "-" + clientSuffix;
            char routeName[] = "ssl_sink";
            char adsHost[] = "10.167.154.38";
            channel_ = ssl_.sslSnkMount(const_cast<char*>(userName.c_str()),
                SSL_SNK_MO_IPC_ROUTE_NAME, routeName,
                SSL_SNK_MO_HOST_LIST, adsHost,
                nullptr);
            if (channel_ < 0)
            {
                throw std::runtime_error(GetSslError(SSL_ALL_CHANNEL, "Unable to mount the SSL sink session"));
            }

            ssl_.sslRegisterClassCallBack(channel_, SSL_EC_DATA, EventCallback, this);
            ssl_.sslRegisterClassCallBack(channel_, SSL_EC_ITEM_STATUS, EventCallback, this);
            ssl_.sslRegisterClassCallBack(channel_, SSL_EC_SESSION_CTL, EventCallback, this);
            ssl_.sslRegisterClassCallBack(channel_, SSL_EC_DEFAULT_HANDLER, EventCallback, this);
        }

        ~SslSubscriber()
        {
            if (channel_ >= 0)
            {
                ssl_.sslDeregisterClassCallBack(channel_, SSL_EC_DATA);
                ssl_.sslDeregisterClassCallBack(channel_, SSL_EC_ITEM_STATUS);
                ssl_.sslDeregisterClassCallBack(channel_, SSL_EC_SESSION_CTL);
                ssl_.sslDeregisterClassCallBack(channel_, SSL_EC_DEFAULT_HANDLER);
                SSL_EVENT_INFO event{};
                event.SessionDismount.SessionStatus = SSL_SS_DELETED;
                event.SessionDismount.Text = const_cast<char*>("");
                ssl_.sslPostEvent(channel_, SSL_ET_SESSION_DISMOUNT, &event);
            }
        }

        void Read(const std::vector<std::pair<int, std::string>>& requests)
        {
            WaitUntil([this]() { return (sessionAccepted_ && serviceUp_) || !error_.empty(); }, SessionTimeoutSeconds,
                "Timed out waiting for the ADS SSL session and service to become ready.");
            ThrowIfError();

            for (const auto& request : requests)
            {
                PostImageRequest(request.first, request.second, requestedFids_[request.first]);
            }

            WaitUntil([this, &requests]()
            {
                if (!error_.empty())
                {
                    return true;
                }
                for (const auto& request : requests)
                {
                    const auto tag = values_.find(request.first);
                    if (tag == values_.end() || !std::all_of(requestedFids_[request.first].begin(), requestedFids_[request.first].end(),
                        [&tag](int fid) { return tag->second.find(fid) != tag->second.end(); }))
                    {
                        return false;
                    }
                }
                return true;
            }, DataTimeoutSeconds, "Timed out waiting for requested RIC FIDs from ADS.");
            ThrowIfError();
        }

        const std::map<int, std::string>& Values(int tag) const
        {
            return values_.at(tag);
        }

        void SetRequestedFids(int tag, const std::vector<int>& fids)
        {
            requestedFids_[tag] = fids;
        }

    private:
        static SSL_EVENT_RETCODE EventCallback(int channel, SSL_EVENT_TYPE event, SSL_EVENT_INFO* info, void* clientData)
        {
            auto* subscriber = static_cast<SslSubscriber*>(clientData);
            if (subscriber != nullptr && info != nullptr)
            {
                try
                {
                    subscriber->OnEvent(channel, event, info);
                }
                catch (...)
                {
                    subscriber->error_ = "Exception while processing an SSL event.";
                }
            }
            return SSL_ER_EVENT_HANDLE_OK;
        }

        void OnEvent(int, SSL_EVENT_TYPE event, SSL_EVENT_INFO* info)
        {
            switch (event)
            {
            case SSL_ET_SESSION_ACCEPTED:
                lastEvent_ = "SSL session accepted";
                sessionAccepted_ = true;
                break;
            case SSL_ET_SESSION_REJECTED:
                error_ = std::string("ADS rejected the SSL session: ") + info->SessionRejected.Text;
                break;
            case SSL_ET_SESSION_DISCONNECTED:
                error_ = std::string("ADS disconnected the SSL session: ") + info->SessionDisconnected.Text;
                break;
            case SSL_ET_SESSION_DISMOUNT:
                error_ = std::string("ADS dismounted the SSL session: ") + info->SessionDismount.Text;
                break;
            case SSL_ET_ITEM_IMAGE:
            case SSL_ET_UNSOLICITED_IMAGE:
            case SSL_ET_ITEM_UPDATE:
            {
                std::ostringstream eventDetails;
                eventDetails << "item data event=" << event
                    << ", item=" << (info->ItemImage.ItemName == nullptr ? "<null>" : info->ItemImage.ItemName)
                    << ", format=" << info->ItemImage.ItemType.DataFormat
                    << ", tag=" << info->ItemImage.ClientItemTag
                    << ", bytes=" << info->ItemImage.DataLength;
                lastEvent_ = eventDetails.str();
                eventLog_.push_back(lastEvent_);
                if (info->ItemImage.ItemType.DataFormat != SSL_DF_MARKETFEED_RECORD
                    || info->ItemImage.ItemName == nullptr
                    || ric_ != info->ItemImage.ItemName)
                {
                    break;
                }

                const int tag = static_cast<int>(info->ItemImage.ClientItemTag);
                const std::map<int, std::string> fields = ParseFields(info->ItemImage.Data, info->ItemImage.DataLength);
                for (const auto& field : fields)
                {
                    values_[tag][field.first] = field.second;
                }
                break;
            }
            case SSL_ET_ITEM_STATUS_CLOSED:
                lastEvent_ = std::string("item closed: ") + (info->ItemStatus.ItemName == nullptr ? "<null>" : info->ItemStatus.ItemName)
                    + ", state=" + std::to_string(info->ItemStatus.StateInfoCode)
                    + ", text=" + (info->ItemStatus.Text == nullptr ? "<none>" : info->ItemStatus.Text);
                error_ = "ADS closed the RIC subscription: " + lastEvent_;
                break;
            case SSL_ET_ITEM_STATUS_OK:
                lastEvent_ = std::string("item status OK: ") + (info->ItemStatus.ItemName == nullptr ? "<null>" : info->ItemStatus.ItemName)
                    + ", service=" + (info->ItemStatus.ServiceName == nullptr ? "<null>" : info->ItemStatus.ServiceName)
                    + ", tag=" + std::to_string(info->ItemStatus.ClientItemTag);
                eventLog_.push_back(lastEvent_);
                break;
            case SSL_ET_ITEM_STATUS_STALE:
                lastEvent_ = std::string("item status stale: ") + (info->ItemStatus.ItemName == nullptr ? "<null>" : info->ItemStatus.ItemName)
                    + ", service=" + (info->ItemStatus.ServiceName == nullptr ? "<null>" : info->ItemStatus.ServiceName)
                    + ", state=" + std::to_string(info->ItemStatus.StateInfoCode)
                    + ", text=" + (info->ItemStatus.Text == nullptr ? "<none>" : info->ItemStatus.Text);
                break;
            case SSL_ET_SERVICE_INFO:
                lastEvent_ = std::string("service info: ") + (info->ServiceInfo.ServiceName == nullptr ? "<null>" : info->ServiceInfo.ServiceName)
                    + ", status=" + std::to_string(info->ServiceInfo.ServiceStatus);
                serviceUp_ = info->ServiceInfo.ServiceStatus == SSL_SS_SERVER_UP;
                break;
            default:
                lastEvent_ = "SSL event " + std::to_string(event);
                eventLog_.push_back(lastEvent_);
                break;
            }
        }

        void PostImageRequest(int tag, const std::string& feed, const std::vector<int>& fids)
        {
            SSL_EVENT_INFO event{};
            std::vector<short> shortFids(fids.begin(), fids.end());
            event.PartialImageReq.ServiceName = const_cast<char*>(feed.c_str());
            event.PartialImageReq.ItemName = const_cast<char*>(ric_.c_str());
            event.PartialImageReq.RequestType = SSL_RT_NORMAL;
            event.PartialImageReq.PriorityClass = 1;
            event.PartialImageReq.PriorityCount = 1;
            event.PartialImageReq.ClientItemTag = tag;
            event.PartialImageReq.Attribute = nullptr;
            event.PartialImageReq.NumberOfFids = static_cast<int>(shortFids.size());
            event.PartialImageReq.FidsList = shortFids.data();

            const int result = ssl_.sslPostEvent(channel_, SSL_ET_PARTIAL_IMAGE_REQ, &event);
            if (result != 0)
            {
                throw std::runtime_error(GetSslError(channel_, "Unable to request " + ric_ + " from " + feed));
            }
        }

        template <typename Predicate>
        void WaitUntil(Predicate condition, int timeoutSeconds, const std::string& timeoutMessage)
        {
            const auto deadline = std::chrono::steady_clock::now() + std::chrono::seconds(timeoutSeconds);
            while (!condition())
            {
                const int result = ssl_.sslDispatchEvent(SSL_ALL_CHANNEL, SSL_EXHAUST_READ);
                if (result < 0)
                {
                    error_ = GetSslError(channel_, "SSL event dispatch failed");
                    break;
                }
                if (std::chrono::steady_clock::now() >= deadline)
                {
                    std::ostringstream details;
                    details << timeoutMessage << " Last event: " << lastEvent_ << ".";
                    for (const std::string& dataEvent : eventLog_)
                    {
                        details << " [" << dataEvent << "]";
                    }
                    throw std::runtime_error(details.str());
                }
                Sleep(10);
            }
        }

        void ThrowIfError() const
        {
            if (!error_.empty())
            {
                throw std::runtime_error(error_);
            }
        }

        std::string GetSslError(int channel, const std::string& message) const
        {
            char* detail = ssl_.sslGetErrorText(channel);
            return detail == nullptr ? message : message + ": " + detail;
        }

        SSL_INTERFACE_TYPE ssl_{};
        int channel_ = -1;
        std::string ric_;
        std::string error_;
        std::string lastEvent_ = "none";
        std::vector<std::string> eventLog_;
        bool sessionAccepted_ = false;
        bool serviceUp_ = false;
        std::map<int, std::vector<int>> requestedFids_;
        std::map<int, std::map<int, std::string>> values_;
    };

    std::map<int, std::string> ReadValues(const std::string& feed, const std::string& ric, const std::vector<int>& fids, int tag, const std::string& clientSuffix)
    {
        std::lock_guard<std::mutex> lock(AdsLock());
        SslSubscriber subscriber(ric, clientSuffix);
        subscriber.SetRequestedFids(tag, fids);
        subscriber.Read({ { tag, feed } });
        return subscriber.Values(tag);
    }

    std::string FormatDifferences(const std::string& ric, const std::vector<int>& fids,
        const std::map<int, std::string>& sit, const std::map<int, std::string>& prod)
    {
        std::ostringstream message;
        message << ric << " differs. ";
        bool first = true;
        for (int fid : fids)
        {
            const auto sitValue = sit.find(fid);
            const auto prodValue = prod.find(fid);
            if (sitValue == sit.end() || prodValue == prod.end() || sitValue->second == prodValue->second)
            {
                continue;
            }

            if (!first)
            {
                message << " | ";
            }
            message << "FID " << fid << ": SIT=" << sitValue->second << "; production=" << prodValue->second;
            first = false;
        }
        return message.str();
    }
}

namespace RTC
{
    void CompareRicFids(const std::string& ric, std::initializer_list<int> fids)
    {
        if (fids.size() == 0)
        {
            throw std::invalid_argument("At least one FID must be specified.");
        }

        const std::vector<int> requestedFids(fids);
        std::lock_guard<std::mutex> lock(AdsLock());
        SslSubscriber subscriber(ric);
        subscriber.SetRequestedFids(SitTag, requestedFids);
        subscriber.SetRequestedFids(ProdTag, requestedFids);
        subscriber.Read({ { SitTag, Sit }, { ProdTag, Prod } });

        const std::string differences = FormatDifferences(ric, requestedFids,
            subscriber.Values(SitTag), subscriber.Values(ProdTag));
        if (differences != ric + " differs. ")
        {
            throw std::runtime_error(differences);
        }
    }

    void VerifyRicFid(const std::string& ric, int fid, const std::string& expectedValue, const std::string& feed, const std::string& clientSuffix)
    {
        const auto values = ReadValues(feed, ric, { fid }, SitTag, clientSuffix);
        const auto actual = values.find(fid);
        if (actual == values.end() || actual->second != expectedValue)
        {
            std::ostringstream message;
            message << "FID " << fid << " of " << ric << " on " << feed << " is unexpected. Expected "
                << expectedValue << ", got " << (actual == values.end() ? "<missing>" : actual->second) << ".";
            throw std::runtime_error(message.str());
        }
    }

    std::string PreviousWorkingDayDate()
    {
        std::time_t date = std::time(nullptr);
        std::tm utc{};
        gmtime_s(&utc, &date);
        utc.tm_hour = 0;
        utc.tm_min = 0;
        utc.tm_sec = 0;
        date = _mkgmtime(&utc) - 24 * 60 * 60;

        do
        {
            gmtime_s(&utc, &date);
            if (utc.tm_wday != 0 && utc.tm_wday != 6)
            {
                break;
            }
            date -= 24 * 60 * 60;
        } while (true);

        static const char* months[] = { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };
        std::ostringstream result;
        if (utc.tm_mday < 10)
        {
            result << '0';
        }
        result << utc.tm_mday << ' ' << months[utc.tm_mon] << ' ' << (utc.tm_year + 1900);
        return result.str();
    }
}
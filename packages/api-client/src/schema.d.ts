export interface paths {
    "/api/v1/address-normalization/review-queue": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Status?: string;
                    ReasonCode?: string;
                    TuNgayUtc?: string;
                    DenNgayUtc?: string;
                    SourceEntityType?: string;
                    Page?: number;
                    PageSize?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressReviewDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressReviewDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressReviewDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/candidates": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    reviewLedgerId?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Address.AddressCandidateDto"][];
                        "application/json": components["schemas"]["eCommerce.Address.AddressCandidateDto"][];
                        "text/json": components["schemas"]["eCommerce.Address.AddressCandidateDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/review-wards": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    provinceCode?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Address.ReviewWardDto"][];
                        "application/json": components["schemas"]["eCommerce.Address.ReviewWardDto"][];
                        "text/json": components["schemas"]["eCommerce.Address.ReviewWardDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/confirm": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Address.ConfirmAddressReviewDto"];
                    "text/json": components["schemas"]["eCommerce.Address.ConfirmAddressReviewDto"];
                    "application/*+json": components["schemas"]["eCommerce.Address.ConfirmAddressReviewDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Address.AddressReviewDto"];
                        "application/json": components["schemas"]["eCommerce.Address.AddressReviewDto"];
                        "text/json": components["schemas"]["eCommerce.Address.AddressReviewDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/reject": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Address.RejectAddressReviewDto"];
                    "text/json": components["schemas"]["eCommerce.Address.RejectAddressReviewDto"];
                    "application/*+json": components["schemas"]["eCommerce.Address.RejectAddressReviewDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Address.AddressReviewDto"];
                        "application/json": components["schemas"]["eCommerce.Address.AddressReviewDto"];
                        "text/json": components["schemas"]["eCommerce.Address.AddressReviewDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/import-unit-mappings": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Address.ImportUnitMappingsDto"];
                    "text/json": components["schemas"]["eCommerce.Address.ImportUnitMappingsDto"];
                    "application/*+json": components["schemas"]["eCommerce.Address.ImportUnitMappingsDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Address.UnitMappingImportDto"];
                        "application/json": components["schemas"]["eCommerce.Address.UnitMappingImportDto"];
                        "text/json": components["schemas"]["eCommerce.Address.UnitMappingImportDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/unit-mapping-imports": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Page?: number;
                    PageSize?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.UnitMappingImportDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.UnitMappingImportDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.UnitMappingImportDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/address-normalization/mappings": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    FromSchemaVersion?: number;
                    ToSchemaVersion?: number;
                    FromLevel?: number;
                    FromCode?: string;
                    IncludeInactive?: boolean;
                    Page?: number;
                    PageSize?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressMappingDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressMappingDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressMappingDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    ChannelCode?: string;
                    ChannelShopId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformancePageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformancePageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformancePageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance/margin": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    ChannelCode?: string;
                    ChannelShopId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceMarginPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceMarginPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceMarginPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance/summary": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    ChannelCode?: string;
                    ChannelShopId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceSummaryDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceSummaryDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceSummaryDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance/summary/margin": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    ChannelCode?: string;
                    ChannelShopId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceSummaryMarginDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceSummaryMarginDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceSummaryMarginDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance/trend": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    DonVi?: components["schemas"]["eCommerce.Reporting.DonViXuHuong"];
                    TuNgay?: string;
                    DenNgay?: string;
                    ChannelCode?: string;
                    ChannelShopId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Channels.ChannelTrendPointDto"][];
                        "application/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelTrendPointDto"][];
                        "text/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelTrendPointDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance/trend/margin": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    DonVi?: components["schemas"]["eCommerce.Reporting.DonViXuHuong"];
                    TuNgay?: string;
                    DenNgay?: string;
                    ChannelCode?: string;
                    ChannelShopId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Channels.ChannelTrendMarginPointDto"][];
                        "application/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelTrendMarginPointDto"][];
                        "text/json": components["schemas"]["eCommerce.Reporting.Channels.ChannelTrendMarginPointDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customers": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Q?: string;
                    Tab?: string;
                    Type?: components["schemas"]["eCommerce.Customers.CustomerType"];
                    LevelId?: string;
                    ConNo?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Customers.CustomerDto, eCommerce.Customers.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Customers.CustomerDto, eCommerce.Customers.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Customers.CustomerDto, eCommerce.Customers.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoKhachInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoKhachInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoKhachInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customers/tabs": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Q?: string;
                    Tab?: string;
                    Type?: components["schemas"]["eCommerce.Customers.CustomerType"];
                    LevelId?: string;
                    ConNo?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerTabCountsDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerTabCountsDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerTabCountsDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customers/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerDetailDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerDetailDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerDetailDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customers/{id}/segment": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.CapNhatPhanKhachInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.CapNhatPhanKhachInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.CapNhatPhanKhachInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerDetailDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerDetailDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerDetailDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customers/{id}/care": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerCareDto"][];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerCareDto"][];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerCareDto"][];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoChamSocInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoChamSocInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoChamSocInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerCareDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerCareDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerCareDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customers/{id}/balance": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.DoiChieuSoDuDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.DoiChieuSoDuDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.DoiChieuSoDuDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customer-levels": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    chiHoatDong?: boolean;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerLevelDto"][];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"][];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"][];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoCapKhachInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoCapKhachInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoCapKhachInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customer-levels/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoCapKhachInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoCapKhachInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoCapKhachInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/customer-levels/{id}/active": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: {
                    isActive?: boolean;
                };
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.CustomerLevelDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    LoaiKy?: components["schemas"]["eCommerce.Reporting.LoaiKyVongQuay"];
                    Ngay?: string;
                    WarehouseId?: string;
                    Sku?: string;
                    MovementClass?: components["schemas"]["eCommerce.Reporting.MovementClass"];
                    BatBuocCoGiaVon?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/cost": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    LoaiKy?: components["schemas"]["eCommerce.Reporting.LoaiKyVongQuay"];
                    Ngay?: string;
                    WarehouseId?: string;
                    Sku?: string;
                    MovementClass?: components["schemas"]["eCommerce.Reporting.MovementClass"];
                    BatBuocCoGiaVon?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverCostPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverCostPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverCostPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/daily-snapshots": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    Sku?: string;
                    WarehouseId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.InventoryDailySnapshotPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryDailySnapshotPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryDailySnapshotPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/slow-moving": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    LoaiKy?: components["schemas"]["eCommerce.Reporting.LoaiKyVongQuay"];
                    Ngay?: string;
                    WarehouseId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.SlowMovingStockPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.SlowMovingStockPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.SlowMovingStockPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/slow-moving/cost": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    LoaiKy?: components["schemas"]["eCommerce.Reporting.LoaiKyVongQuay"];
                    Ngay?: string;
                    WarehouseId?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.SlowMovingStockCostPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.SlowMovingStockCostPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.SlowMovingStockCostPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/aging": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Ngay?: string;
                    WarehouseId?: string;
                    Sku?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.InventoryAgingDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryAgingDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryAgingDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/warehouses": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.Inventory.InventoryReportWarehouseDto"][];
                        "application/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryReportWarehouseDto"][];
                        "text/json": components["schemas"]["eCommerce.Reporting.Inventory.InventoryReportWarehouseDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/balance": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    customerId?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Loyalty.LoyaltyBalanceDto"];
                        "application/json": components["schemas"]["eCommerce.Loyalty.LoyaltyBalanceDto"];
                        "text/json": components["schemas"]["eCommerce.Loyalty.LoyaltyBalanceDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/ledger": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    CustomerId?: string;
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyLedgerEntryDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyLedgerEntryDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyLedgerEntryDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/preview": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Loyalty.PreviewRedeemDto"];
                    "text/json": components["schemas"]["eCommerce.Loyalty.PreviewRedeemDto"];
                    "application/*+json": components["schemas"]["eCommerce.Loyalty.PreviewRedeemDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Loyalty.RedeemPreviewDto"];
                        "application/json": components["schemas"]["eCommerce.Loyalty.RedeemPreviewDto"];
                        "text/json": components["schemas"]["eCommerce.Loyalty.RedeemPreviewDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/adjustments": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Status?: string;
                    CustomerId?: string;
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyAdjustmentRequestDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyAdjustmentRequestDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyAdjustmentRequestDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/adjust": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Loyalty.AdjustPointsDto"];
                    "text/json": components["schemas"]["eCommerce.Loyalty.AdjustPointsDto"];
                    "application/*+json": components["schemas"]["eCommerce.Loyalty.AdjustPointsDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                        "application/json": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                        "text/json": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/adjustments/{id}/approve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                        "application/json": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                        "text/json": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/adjustments/{id}/reject": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Loyalty.RejectAdjustmentDto"];
                    "text/json": components["schemas"]["eCommerce.Loyalty.RejectAdjustmentDto"];
                    "application/*+json": components["schemas"]["eCommerce.Loyalty.RejectAdjustmentDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                        "application/json": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                        "text/json": components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/loyalty/reconciliation": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    customerId?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Loyalty.LoyaltyReconciliationDto"];
                        "application/json": components["schemas"]["eCommerce.Loyalty.LoyaltyReconciliationDto"];
                        "text/json": components["schemas"]["eCommerce.Loyalty.LoyaltyReconciliationDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/batches": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Notification.CreateBatchDto"];
                    "text/json": components["schemas"]["eCommerce.Notification.CreateBatchDto"];
                    "application/*+json": components["schemas"]["eCommerce.Notification.CreateBatchDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Notification.NotificationBatchDto"];
                        "application/json": components["schemas"]["eCommerce.Notification.NotificationBatchDto"];
                        "text/json": components["schemas"]["eCommerce.Notification.NotificationBatchDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/batches/{id}/approve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Notification.NotificationBatchDto"];
                        "application/json": components["schemas"]["eCommerce.Notification.NotificationBatchDto"];
                        "text/json": components["schemas"]["eCommerce.Notification.NotificationBatchDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/queue": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Status?: components["schemas"]["eCommerce.Notification.NotificationQueueStatus"];
                    ChannelKind?: components["schemas"]["eCommerce.Notification.ChannelKind"];
                    TuNgayUtc?: string;
                    DenNgayUtc?: string;
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationQueueItemDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationQueueItemDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationQueueItemDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/queue/{id}/events": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Notification.NotificationQueueEventDto"][];
                        "application/json": components["schemas"]["eCommerce.Notification.NotificationQueueEventDto"][];
                        "text/json": components["schemas"]["eCommerce.Notification.NotificationQueueEventDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/templates": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationTemplateDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationTemplateDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationTemplateDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Notification.CreateTemplateDto"];
                    "text/json": components["schemas"]["eCommerce.Notification.CreateTemplateDto"];
                    "application/*+json": components["schemas"]["eCommerce.Notification.CreateTemplateDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Notification.NotificationTemplateDto"];
                        "application/json": components["schemas"]["eCommerce.Notification.NotificationTemplateDto"];
                        "text/json": components["schemas"]["eCommerce.Notification.NotificationTemplateDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/templates/{id}/versions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Notification.PublishTemplateVersionDto"];
                    "text/json": components["schemas"]["eCommerce.Notification.PublishTemplateVersionDto"];
                    "application/*+json": components["schemas"]["eCommerce.Notification.PublishTemplateVersionDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Notification.NotificationTemplateVersionDto"];
                        "application/json": components["schemas"]["eCommerce.Notification.NotificationTemplateVersionDto"];
                        "text/json": components["schemas"]["eCommerce.Notification.NotificationTemplateVersionDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/templates/{id}/archive": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content?: never;
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/notifications/templates/preview": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Notification.PreviewTemplateDto"];
                    "text/json": components["schemas"]["eCommerce.Notification.PreviewTemplateDto"];
                    "application/*+json": components["schemas"]["eCommerce.Notification.PreviewTemplateDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Notification.PreviewResultDto"];
                        "application/json": components["schemas"]["eCommerce.Notification.PreviewResultDto"];
                        "text/json": components["schemas"]["eCommerce.Notification.PreviewResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Page?: number;
                    PageSize?: number;
                    OrderId?: string;
                    Status?: string;
                    GoodsStatus?: string;
                    RefundStatus?: string;
                    FromUtc?: string;
                    ToUtc?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.CreateOrderReturnInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.CreateOrderReturnInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.CreateOrderReturnInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/history": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    skipCount?: number;
                    maxResultCount?: number;
                };
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/cancel": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.LyDoTraHangInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.LyDoTraHangInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.LyDoTraHangInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/approve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/reject": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.LyDoTraHangInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.LyDoTraHangInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.LyDoTraHangInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/receipt": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.ReceiveOrderReturnInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.ReceiveOrderReturnInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.ReceiveOrderReturnInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/refund/manual": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.GhiNhanHoanTienInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.GhiNhanHoanTienInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.GhiNhanHoanTienInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/refund/settle": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.ChotTienHoanInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.ChotTienHoanInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.ChotTienHoanInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/refund": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Sales.Dtos.HoanQuaCongInput"];
                    "text/json": components["schemas"]["eCommerce.Sales.Dtos.HoanQuaCongInput"];
                    "application/*+json": components["schemas"]["eCommerce.Sales.Dtos.HoanQuaCongInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/order-returns/{id}/close": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/orders": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Page?: number;
                    PageSize?: number;
                    SkipCount?: number;
                    Tab?: string;
                    Q?: string;
                    FulfillmentStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
                    Type?: components["schemas"]["eCommerce.OrderType"];
                    Source?: components["schemas"]["eCommerce.OrderSource"];
                    WarehouseId?: string;
                    CustomerId?: string;
                    FromUtc?: string;
                    ToUtc?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderListItemDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderListItemDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderListItemDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/orders/tabs": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Page?: number;
                    PageSize?: number;
                    SkipCount?: number;
                    Tab?: string;
                    Q?: string;
                    FulfillmentStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
                    Type?: components["schemas"]["eCommerce.OrderType"];
                    Source?: components["schemas"]["eCommerce.OrderSource"];
                    WarehouseId?: string;
                    CustomerId?: string;
                    FromUtc?: string;
                    ToUtc?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderTabCountsDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderTabCountsDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderTabCountsDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/orders/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderDetailDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderDetailDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderDetailDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/orders/{id}/history": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    skipCount?: number;
                    maxResultCount?: number;
                };
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderStatusHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderStatusHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderStatusHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/orders/{id}/transitions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.ChangeOrderStatusBody"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.ChangeOrderStatusBody"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.ChangeOrderStatusBody"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/orders/{id}/cancel": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.CancelOrderBody"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.CancelOrderBody"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.CancelOrderBody"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/bills": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Q?: string;
                    WarehouseId?: string;
                    CashSessionId?: string;
                    CustomerId?: string;
                    Status?: components["schemas"]["eCommerce.Pos.RetailBillStatus"];
                    FromUtc?: string;
                    ToUtc?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailBillDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailBillDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailBillDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillDto"];
                    "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillDto"];
                    "application/*+json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillResultDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillResultDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/bills/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/bills/{id}/void": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.VoidRetailBillDto"];
                    "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.VoidRetailBillDto"];
                    "application/*+json": components["schemas"]["eCommerce.Application.Contracts.Pos.VoidRetailBillDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.VoidRetailBillResultDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.VoidRetailBillResultDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.VoidRetailBillResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/sessions/current": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    warehouseId?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/sessions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    warehouseId?: string;
                    fromUtc?: string;
                    toUtc?: string;
                    page?: number;
                    pageSize?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Pos.CashSessionDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Pos.CashSessionDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Pos.CashSessionDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/sessions/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/sessions/open": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.OpenCashSessionDto"];
                    "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.OpenCashSessionDto"];
                    "application/*+json": components["schemas"]["eCommerce.Application.Contracts.Pos.OpenCashSessionDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/sessions/{id}/close": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CloseCashSessionDto"];
                    "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CloseCashSessionDto"];
                    "application/*+json": components["schemas"]["eCommerce.Application.Contracts.Pos.CloseCashSessionDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/returns": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    RetailBillId?: string;
                    WarehouseId?: string;
                    FromUtc?: string;
                    ToUtc?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailReturnDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailReturnDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailReturnDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailReturnDto"];
                    "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailReturnDto"];
                    "application/*+json": components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailReturnDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/pos/returns/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/products": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Q?: string;
                    Status?: string;
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.HttpApi.Dtos.ProductListItemDto, eCommerce.HttpApi, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.HttpApi.Dtos.ProductListItemDto, eCommerce.HttpApi, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.HttpApi.Dtos.ProductListItemDto, eCommerce.HttpApi, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Catalog.Dtos.CreateProductDto"];
                    "text/json": components["schemas"]["eCommerce.Catalog.Dtos.CreateProductDto"];
                    "application/*+json": components["schemas"]["eCommerce.Catalog.Dtos.CreateProductDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ProductDetailDto"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ProductDetailDto"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ProductDetailDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/products/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ProductDetailDto"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ProductDetailDto"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ProductDetailDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/products/lookup": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    q?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ProductLookupResultDto"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ProductLookupResultDto"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ProductLookupResultDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/promotion": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Status?: components["schemas"]["eCommerce.Promotions.PromotionStatus"];
                    Kind?: components["schemas"]["eCommerce.Promotions.PromotionKind"];
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.PromotionListItemDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.PromotionListItemDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.PromotionListItemDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Promotions.Contracts.CreatePromotionDto"];
                    "text/json": components["schemas"]["eCommerce.Promotions.Contracts.CreatePromotionDto"];
                    "application/*+json": components["schemas"]["eCommerce.Promotions.Contracts.CreatePromotionDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/promotion/rule-catalog": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.PromotionRuleCatalogItemDto"][];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionRuleCatalogItemDto"][];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionRuleCatalogItemDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/promotion/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDetailDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDetailDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDetailDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/promotion/{id}/save-tree": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeInput"];
                    "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeInput"];
                    "application/*+json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeValidationResultDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeValidationResultDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeValidationResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/promotion/{id}/approve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/promotion/{id}/set-status": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Promotions.Contracts.SetPromotionStatusInput"];
                    "text/json": components["schemas"]["eCommerce.Promotions.Contracts.SetPromotionStatusInput"];
                    "application/*+json": components["schemas"]["eCommerce.Promotions.Contracts.SetPromotionStatusInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.PromotionDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/revenue": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    Nguon?: components["schemas"]["eCommerce.Reporting.NguonBaoCao"];
                    TheoThang?: boolean;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.BaoCaoDoanhThuDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.BaoCaoDoanhThuDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.BaoCaoDoanhThuDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/orders/summary": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.TongQuanDonHangDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.TongQuanDonHangDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.TongQuanDonHangDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory/summary": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Ngay?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.TongQuanTonKhoDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.TongQuanTonKhoDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.TongQuanTonKhoDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/dashboard": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.TongQuanDashboardDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.TongQuanDashboardDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.TongQuanDashboardDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/gross-margin": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                    Nguon?: components["schemas"]["eCommerce.Reporting.NguonBaoCao"];
                    TheoThang?: boolean;
                    Sku?: string;
                    BatBuocCoGiaVon?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.GrossMarginReportDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.GrossMarginReportDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.GrossMarginReportDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/data-quality": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    TuNgay?: string;
                    DenNgay?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.DataQualityReportDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.DataQualityReportDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.DataQualityReportDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/aggregate": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.ChayTongHopInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.ChayTongHopInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.ChayTongHopInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.KetQuaTongHopDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.KetQuaTongHopDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.KetQuaTongHopDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/rebuild": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.StartRebuildInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.StartRebuildInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.StartRebuildInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/rebuild/{runId}/resume": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    runId: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/rebuild/{runId}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    runId: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.LanChayDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/rebuilds": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    SkipCount?: number;
                    MaxResultCount?: number;
                    Projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
                    Status?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.LanChayPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.LanChayPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.LanChayPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/period-close": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.ClosePeriodInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.ClosePeriodInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.ClosePeriodInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/period-close/{id}/reopen": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.ReopenPeriodInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.ReopenPeriodInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.ReopenPeriodInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/period-close/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.KyChotDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/period-closes": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    SkipCount?: number;
                    MaxResultCount?: number;
                    Status?: components["schemas"]["eCommerce.Reporting.RepPeriodStatus"];
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.KyChotPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.KyChotPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.KyChotPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/reconciliation": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.RunReconciliationInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.RunReconciliationInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.RunReconciliationInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.KetQuaDoiChieuDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.KetQuaDoiChieuDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.KetQuaDoiChieuDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/drift": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    Projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
                    TuNgay?: string;
                    DenNgay?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.DriftReportDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.DriftReportDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.DriftReportDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/inventory-turnover/export": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.Inventory.ExportInventoryTurnoverInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.Inventory.ExportInventoryTurnoverInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.Inventory.ExportInventoryTurnoverInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet": string;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/channel-performance/export": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Reporting.Channels.ExportChannelPerformanceInput"];
                    "text/json": components["schemas"]["eCommerce.Reporting.Channels.ExportChannelPerformanceInput"];
                    "application/*+json": components["schemas"]["eCommerce.Reporting.Channels.ExportChannelPerformanceInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet": string;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/reports/consistency-checks": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    SkipCount?: number;
                    MaxResultCount?: number;
                    Projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
                    FromDate?: string;
                    ToDate?: string;
                    DaXuLy?: boolean;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Reporting.LechSoPageDto"];
                        "application/json": components["schemas"]["eCommerce.Reporting.LechSoPageDto"];
                        "text/json": components["schemas"]["eCommerce.Reporting.LechSoPageDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/staff": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.StaffDto"][];
                        "application/json": components["schemas"]["eCommerce.Customers.StaffDto"][];
                        "text/json": components["schemas"]["eCommerce.Customers.StaffDto"][];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoNhanVienInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoNhanVienInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoNhanVienInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.StaffDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.StaffDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.StaffDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/staff/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoNhanVienInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoNhanVienInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoNhanVienInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.StaffDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.StaffDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.StaffDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/stores": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.StoreDto"][];
                        "application/json": components["schemas"]["eCommerce.Customers.StoreDto"][];
                        "text/json": components["schemas"]["eCommerce.Customers.StoreDto"][];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoCuaHangInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoCuaHangInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoCuaHangInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.StoreDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.StoreDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.StoreDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/stores/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoCuaHangInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoCuaHangInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoCuaHangInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.StoreDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.StoreDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.StoreDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/departments": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.DepartmentDto"][];
                        "application/json": components["schemas"]["eCommerce.Customers.DepartmentDto"][];
                        "text/json": components["schemas"]["eCommerce.Customers.DepartmentDto"][];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoPhongBanInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoPhongBanInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoPhongBanInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.DepartmentDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.DepartmentDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.DepartmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/departments/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.TaoPhongBanInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.TaoPhongBanInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.TaoPhongBanInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.DepartmentDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.DepartmentDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.DepartmentDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/data-scopes": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.RoleDataScopeDto"][];
                        "application/json": components["schemas"]["eCommerce.Customers.RoleDataScopeDto"][];
                        "text/json": components["schemas"]["eCommerce.Customers.RoleDataScopeDto"][];
                    };
                };
            };
        };
        put: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.DatPhamViDuLieuInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.DatPhamViDuLieuInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.DatPhamViDuLieuInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.RoleDataScopeDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.RoleDataScopeDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.RoleDataScopeDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/data-scopes/me": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.PhamViCuaToiDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.PhamViCuaToiDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.PhamViCuaToiDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/settings/permissions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.PermissionMatrixDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.PermissionMatrixDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.PermissionMatrixDto"];
                    };
                };
            };
        };
        put: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Customers.DatQuyenInput"];
                    "text/json": components["schemas"]["eCommerce.Customers.DatQuyenInput"];
                    "application/*+json": components["schemas"]["eCommerce.Customers.DatQuyenInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Customers.DatQuyenKetQuaDto"];
                        "application/json": components["schemas"]["eCommerce.Customers.DatQuyenKetQuaDto"];
                        "text/json": components["schemas"]["eCommerce.Customers.DatQuyenKetQuaDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/orders/{orderId}/shipments": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    orderId: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CreateShipmentDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CreateShipmentDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.CreateShipmentDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/cancel": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.CancelShipmentRequest"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.CancelShipmentRequest"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.CancelShipmentRequest"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    OrderId?: string;
                    Status?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
                    ProviderCode?: string;
                    CreatedFromUtc?: string;
                    CreatedToUtc?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/create-attempts": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/estimate-order-fee": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.EstimateOrderShippingFeeDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.EstimateOrderShippingFeeDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.EstimateOrderShippingFeeDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/estimate-cart-fee": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.EstimateCartShippingFeeDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.EstimateCartShippingFeeDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.EstimateCartShippingFeeDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/carriers": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.ListResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.ListResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.ListResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.UpsertCarrierDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.UpsertCarrierDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.UpsertCarrierDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/rates": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    ProviderCode?: string;
                    FromProvinceCode?: string;
                    ToProvinceCode?: string;
                    EffectiveOn?: string;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShippingRateDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShippingRateDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShippingRateDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/rates/import": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRatesDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRatesDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRatesDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRatesResultDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRatesResultDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRatesResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/events": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentEventDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentEventDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentEventDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/reconcile": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ReconcileResultDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ReconcileResultDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ReconcileResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/override-status": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.OverrideShipmentStatusRequest"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.OverrideShipmentStatusRequest"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.OverrideShipmentStatusRequest"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/discrepancies": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    ShipmentId?: string;
                    Kind?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDiscrepancyKind"];
                    Resolved?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.DiscrepancyDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.DiscrepancyDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.DiscrepancyDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/discrepancies/{id}/resolve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.ResolveDiscrepancyRequest"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.ResolveDiscrepancyRequest"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.ResolveDiscrepancyRequest"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.DiscrepancyDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.DiscrepancyDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.DiscrepancyDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/status-mappings": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    ProviderCode?: string;
                    ProviderStatusCode?: string;
                    IsConfirmedByCarrier?: boolean;
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.UpsertStatusMappingDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.UpsertStatusMappingDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.UpsertStatusMappingDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/status-mappings/{id}/approve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/cod": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentCodDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentCodDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentCodDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/cod-adjustments": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    SkipCount?: number;
                    MaxResultCount?: number;
                };
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CodAdjustmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CodAdjustmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CodAdjustmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.RequestCodAdjustmentDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.RequestCodAdjustmentDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.RequestCodAdjustmentDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/cod-adjustments/{adjustmentId}/verify": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    adjustmentId: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.VerifyCodAdjustmentDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.VerifyCodAdjustmentDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.VerifyCodAdjustmentDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/cod-adjustments/{adjustmentId}/approve": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    adjustmentId: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/cod-adjustments/{adjustmentId}/reject": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    adjustmentId: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReasonDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReasonDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReasonDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/cod-adjustments/{adjustmentId}/close-unknown": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    adjustmentId: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReasonDto"];
                    "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReasonDto"];
                    "application/*+json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReasonDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/shipping/shipments/{id}/cod-reconcile": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReconcileResultDto"];
                        "application/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReconcileResultDto"];
                        "text/json": components["schemas"]["eCommerce.ShippingHub.Shipments.CodReconcileResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/stock/balances": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    warehouseId?: string;
                    sku?: string;
                    page?: number;
                    pageSize?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockBalanceDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockBalanceDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockBalanceDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/stock/bills": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    direction?: components["schemas"]["eCommerce.Inventory.StockDocumentDirection"];
                    status?: components["schemas"]["eCommerce.Inventory.StockDocumentStatus"];
                    mode?: components["schemas"]["eCommerce.Inventory.StockDocumentMode"];
                    warehouseId?: string;
                    fromUtc?: string;
                    toUtc?: string;
                    page?: number;
                    pageSize?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockDocumentDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockDocumentDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockDocumentDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.CreateStockDocumentDto"];
                    "text/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.CreateStockDocumentDto"];
                    "application/*+json": components["schemas"]["eCommerce.Application.Contracts.Inventory.CreateStockDocumentDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/stock/bills/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/stock/bills/{id}/lines": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentLineDto"][];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentLineDto"][];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentLineDto"][];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/stock/bills/{id}/post": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Inventory.PostStockDocumentResultDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.PostStockDocumentResultDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.PostStockDocumentResultDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/stock/bills/{id}/cancel": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                        "application/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                        "text/json": components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/system/ping": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+PingResult"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+PingResult"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+PingResult"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/system/me": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+MeResult"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+MeResult"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+MeResult"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/system/permissions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    names?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+PermissionsResult"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+PermissionsResult"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.SystemController+PermissionsResult"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    PromotionId?: string;
                    Status?: components["schemas"]["eCommerce.Promotions.VoucherCodeStatus"];
                    Code?: string;
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.VoucherDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.VoucherDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.VoucherDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDetailDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDetailDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDetailDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher/generate": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.Promotions.Contracts.GenerateVouchersDto"];
                    "text/json": components["schemas"]["eCommerce.Promotions.Contracts.GenerateVouchersDto"];
                    "application/*+json": components["schemas"]["eCommerce.Promotions.Contracts.GenerateVouchersDto"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.GeneratedVouchersDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.GeneratedVouchersDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.GeneratedVouchersDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher/{id}/issue": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher/{id}/revoke": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.VoucherReasonInput"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.VoucherReasonInput"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.VoucherReasonInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher/{id}/override-limit": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: {
                content: {
                    "application/json": components["schemas"]["eCommerce.HttpApi.Controllers.VoucherOverrideLimitInput"];
                    "text/json": components["schemas"]["eCommerce.HttpApi.Controllers.VoucherOverrideLimitInput"];
                    "application/*+json": components["schemas"]["eCommerce.HttpApi.Controllers.VoucherOverrideLimitInput"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                        "application/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                        "text/json": components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/voucher/redemptions": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: {
                    OrderId?: string;
                    Status?: components["schemas"]["eCommerce.Promotions.PromotionRedemptionStatus"];
                    CustomerId?: string;
                    PromotionId?: string;
                    Page?: number;
                    PageSize?: number;
                    Sort?: string;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "text/plain": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.RedemptionDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "application/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.RedemptionDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                        "text/json": components["schemas"]["eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.RedemptionDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
}
export type webhooks = Record<string, never>;
export interface components {
    schemas: {
        "Volo.Abp.Application.Dtos.ListResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierDto"][] | null;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Address.AddressMappingDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Address.AddressMappingDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Address.AddressReviewDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Address.AddressReviewDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Address.UnitMappingImportDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Address.UnitMappingImportDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Inventory.HanMucKenhDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Inventory.HanMucKenhDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Inventory.StockBalanceDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Inventory.StockBalanceDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Inventory.StockDocumentDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.CashSessionDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailBillDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Pos.RetailReturnDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderListItemDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Sales.OrderListItemDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Application.Contracts.Sales.OrderStatusHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Sales.OrderStatusHistoryDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Catalog.Dtos.BrandDto, eCommerce.Catalog.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Catalog.Dtos.BrandDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Catalog.Dtos.CategoryDto, eCommerce.Catalog.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Catalog.Dtos.CategoryDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Catalog.Dtos.HienThiKenhDto, eCommerce.Catalog.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Catalog.Dtos.HienThiKenhDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Catalog.Dtos.ProductDto, eCommerce.Catalog.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Catalog.Dtos.ProductDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Catalog.Dtos.ProductMediaDto, eCommerce.Catalog.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Catalog.Dtos.ProductMediaDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Channels.Dtos.ChannelShopDto, eCommerce.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Channels.Dtos.ChannelShopDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Customers.CustomerDto, eCommerce.Customers.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Customers.CustomerDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Customers.CustomerGroupDto, eCommerce.Customers.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Customers.CustomerGroupDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Inventory.DongLechDto, eCommerce.Reconciliation.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Inventory.DongLechDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Inventory.LuotDoiSoatDto, eCommerce.Reconciliation.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Inventory.LuotDoiSoatDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Loyalty.LoyaltyAdjustmentRequestDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Loyalty.LoyaltyLedgerEntryDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Loyalty.LoyaltyLedgerEntryDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Messaging.DlqDto, eCommerce.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Messaging.DlqDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Notification.NotificationQueueItemDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Notification.NotificationQueueItemDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Notification.NotificationTemplateDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Notification.NotificationTemplateDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Promotions.Contracts.PromotionListItemDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionListItemDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Promotions.Contracts.RedemptionDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Promotions.Contracts.RedemptionDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Promotions.Contracts.VoucherDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Reconciliation.Dtos.PaymentDiscrepancyDto, eCommerce.Reconciliation.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Reconciliation.Dtos.PaymentDiscrepancyDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Reconciliation.Dtos.PaymentReconciliationLineDto, eCommerce.Reconciliation.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Reconciliation.Dtos.PaymentReconciliationLineDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Reconciliation.Dtos.PaymentReconciliationRunDto, eCommerce.Reconciliation.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Reconciliation.Dtos.PaymentReconciliationRunDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Sales.Dtos.OrderReturnDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.Sales.Dtos.OrderReturnHistoryDto, eCommerce.Sales.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Sales.Dtos.OrderReturnHistoryDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.CodAdjustmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.DiscrepancyDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.DiscrepancyDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShipmentEventDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentEventDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.Application.Dtos.PagedResultDto`1[[eCommerce.ShippingHub.Shipments.ShippingRateDto, eCommerce.ShippingHub.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShippingRateDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationAuthConfigurationDto": {
            grantedPolicies?: {
                [key: string]: boolean;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationConfigurationDto": {
            localization?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationLocalizationConfigurationDto"];
            auth?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationAuthConfigurationDto"];
            setting?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationSettingConfigurationDto"];
            currentUser?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.CurrentUserDto"];
            features?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationFeatureConfigurationDto"];
            globalFeatures?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationGlobalFeatureConfigurationDto"];
            multiTenancy?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.MultiTenancy.MultiTenancyInfoDto"];
            currentTenant?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.MultiTenancy.CurrentTenantDto"];
            timing?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.TimingDto"];
            clock?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ClockDto"];
            objectExtensions?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ObjectExtensionsDto"];
            extraProperties?: {
                [key: string]: unknown;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationFeatureConfigurationDto": {
            values?: {
                [key: string]: string | null;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationGlobalFeatureConfigurationDto": {
            enabledFeatures?: string[] | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationLocalizationConfigurationDto": {
            values?: {
                [key: string]: {
                    [key: string]: string;
                };
            } | null;
            resources?: {
                [key: string]: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationLocalizationResourceDto"];
            } | null;
            languages?: components["schemas"]["Volo.Abp.Localization.LanguageInfo"][] | null;
            currentCulture?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.CurrentCultureDto"];
            defaultResourceName?: string | null;
            languagesMap?: {
                [key: string]: components["schemas"]["Volo.Abp.NameValue"][];
            } | null;
            languageFilesMap?: {
                [key: string]: components["schemas"]["Volo.Abp.NameValue"][];
            } | null;
            useRouteBasedCulture?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationLocalizationDto": {
            resources?: {
                [key: string]: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationLocalizationResourceDto"];
            } | null;
            currentCulture?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.CurrentCultureDto"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationLocalizationResourceDto": {
            texts?: {
                [key: string]: string;
            } | null;
            baseResources?: string[] | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ApplicationSettingConfigurationDto": {
            values?: {
                [key: string]: string | null;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ClockDto": {
            kind?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.CurrentCultureDto": {
            displayName?: string | null;
            englishName?: string | null;
            threeLetterIsoLanguageName?: string | null;
            twoLetterIsoLanguageName?: string | null;
            isRightToLeft?: boolean;
            cultureName?: string | null;
            name?: string | null;
            nativeName?: string | null;
            dateTimeFormat?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.DateTimeFormatDto"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.CurrentUserDto": {
            isAuthenticated?: boolean;
            /** Format: uuid */
            id?: string | null;
            /** Format: uuid */
            tenantId?: string | null;
            /** Format: uuid */
            impersonatorUserId?: string | null;
            /** Format: uuid */
            impersonatorTenantId?: string | null;
            impersonatorUserName?: string | null;
            impersonatorTenantName?: string | null;
            userName?: string | null;
            name?: string | null;
            surName?: string | null;
            email?: string | null;
            emailVerified?: boolean;
            phoneNumber?: string | null;
            phoneNumberVerified?: boolean;
            roles?: string[] | null;
            sessionId?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.DateTimeFormatDto": {
            calendarAlgorithmType?: string | null;
            dateTimeFormatLong?: string | null;
            shortDatePattern?: string | null;
            fullDateTimePattern?: string | null;
            dateSeparator?: string | null;
            shortTimePattern?: string | null;
            longTimePattern?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.IanaTimeZone": {
            timeZoneName?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.EntityExtensionDto": {
            properties?: {
                [key: string]: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyDto"];
            } | null;
            configuration?: {
                [key: string]: unknown;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionEnumDto": {
            fields?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionEnumFieldDto"][] | null;
            localizationResource?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionEnumFieldDto": {
            name?: string | null;
            value?: unknown;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiCreateDto": {
            isAvailable?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiDto": {
            onGet?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiGetDto"];
            onCreate?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiCreateDto"];
            onUpdate?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiUpdateDto"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiGetDto": {
            isAvailable?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiUpdateDto": {
            isAvailable?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyAttributeDto": {
            typeSimple?: string | null;
            config?: {
                [key: string]: unknown;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyDto": {
            type?: string | null;
            typeSimple?: string | null;
            displayName?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.LocalizableStringDto"];
            api?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyApiDto"];
            ui?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiDto"];
            policy?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyPolicyDto"];
            attributes?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyAttributeDto"][] | null;
            configuration?: {
                [key: string]: unknown;
            } | null;
            defaultValue?: unknown;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyFeaturePolicyDto": {
            features?: string[] | null;
            requiresAll?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyGlobalFeaturePolicyDto": {
            features?: string[] | null;
            requiresAll?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyPermissionPolicyDto": {
            permissionNames?: string[] | null;
            requiresAll?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyPolicyDto": {
            globalFeatures?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyGlobalFeaturePolicyDto"];
            features?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyFeaturePolicyDto"];
            permissions?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyPermissionPolicyDto"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiDto": {
            onTable?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiTableDto"];
            onCreateForm?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiFormDto"];
            onEditForm?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiFormDto"];
            lookup?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiLookupDto"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiFormDto": {
            isVisible?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiLookupDto": {
            url?: string | null;
            resultListPropertyName?: string | null;
            displayPropertyName?: string | null;
            valuePropertyName?: string | null;
            filterParamName?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionPropertyUiTableDto": {
            isVisible?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.LocalizableStringDto": {
            name?: string | null;
            resource?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ModuleExtensionDto": {
            entities?: {
                [key: string]: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.EntityExtensionDto"];
            } | null;
            configuration?: {
                [key: string]: unknown;
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ObjectExtensionsDto": {
            modules?: {
                [key: string]: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ModuleExtensionDto"];
            } | null;
            enums?: {
                [key: string]: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending.ExtensionEnumDto"];
            } | null;
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.TimeZone": {
            iana?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.IanaTimeZone"];
            windows?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.WindowsTimeZone"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.TimingDto": {
            timeZone?: components["schemas"]["Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.TimeZone"];
        };
        "Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.WindowsTimeZone": {
            timeZoneId?: string | null;
        };
        "Volo.Abp.AspNetCore.Mvc.MultiTenancy.CurrentTenantDto": {
            /** Format: uuid */
            id?: string | null;
            name?: string | null;
            isAvailable?: boolean;
        };
        "Volo.Abp.AspNetCore.Mvc.MultiTenancy.MultiTenancyInfoDto": {
            isEnabled?: boolean;
            userSharingStrategy?: components["schemas"]["Volo.Abp.MultiTenancy.TenantUserSharingStrategy"];
        };
        "Volo.Abp.Http.Modeling.ActionApiDescriptionModel": {
            uniqueName?: string | null;
            name?: string | null;
            httpMethod?: string | null;
            url?: string | null;
            supportedVersions?: string[] | null;
            parametersOnMethod?: components["schemas"]["Volo.Abp.Http.Modeling.MethodParameterApiDescriptionModel"][] | null;
            parameters?: components["schemas"]["Volo.Abp.Http.Modeling.ParameterApiDescriptionModel"][] | null;
            returnValue?: components["schemas"]["Volo.Abp.Http.Modeling.ReturnValueApiDescriptionModel"];
            allowAnonymous?: boolean | null;
            authorizeDatas?: components["schemas"]["Volo.Abp.Http.Modeling.AuthorizeDataApiDescriptionModel"][] | null;
            implementFrom?: string | null;
            summary?: string | null;
            remarks?: string | null;
            description?: string | null;
            displayName?: string | null;
        };
        "Volo.Abp.Http.Modeling.ApplicationApiDescriptionModel": {
            modules?: {
                [key: string]: components["schemas"]["Volo.Abp.Http.Modeling.ModuleApiDescriptionModel"];
            } | null;
            types?: {
                [key: string]: components["schemas"]["Volo.Abp.Http.Modeling.TypeApiDescriptionModel"];
            } | null;
        };
        "Volo.Abp.Http.Modeling.AuthorizeDataApiDescriptionModel": {
            policy?: string | null;
            roles?: string | null;
        };
        "Volo.Abp.Http.Modeling.ControllerApiDescriptionModel": {
            controllerName?: string | null;
            controllerGroupName?: string | null;
            isRemoteService?: boolean;
            isIntegrationService?: boolean;
            apiVersion?: string | null;
            type?: string | null;
            summary?: string | null;
            remarks?: string | null;
            description?: string | null;
            displayName?: string | null;
            interfaces?: components["schemas"]["Volo.Abp.Http.Modeling.ControllerInterfaceApiDescriptionModel"][] | null;
            actions?: {
                [key: string]: components["schemas"]["Volo.Abp.Http.Modeling.ActionApiDescriptionModel"];
            } | null;
        };
        "Volo.Abp.Http.Modeling.ControllerInterfaceApiDescriptionModel": {
            type?: string | null;
            name?: string | null;
            methods?: components["schemas"]["Volo.Abp.Http.Modeling.InterfaceMethodApiDescriptionModel"][] | null;
        };
        "Volo.Abp.Http.Modeling.InterfaceMethodApiDescriptionModel": {
            name?: string | null;
            parametersOnMethod?: components["schemas"]["Volo.Abp.Http.Modeling.MethodParameterApiDescriptionModel"][] | null;
            returnValue?: components["schemas"]["Volo.Abp.Http.Modeling.ReturnValueApiDescriptionModel"];
        };
        "Volo.Abp.Http.Modeling.MethodParameterApiDescriptionModel": {
            name?: string | null;
            typeAsString?: string | null;
            type?: string | null;
            typeSimple?: string | null;
            isOptional?: boolean;
            defaultValue?: unknown;
            summary?: string | null;
            description?: string | null;
            displayName?: string | null;
        };
        "Volo.Abp.Http.Modeling.ModuleApiDescriptionModel": {
            rootPath?: string | null;
            remoteServiceName?: string | null;
            controllers?: {
                [key: string]: components["schemas"]["Volo.Abp.Http.Modeling.ControllerApiDescriptionModel"];
            } | null;
        };
        "Volo.Abp.Http.Modeling.ParameterApiDescriptionModel": {
            nameOnMethod?: string | null;
            name?: string | null;
            jsonName?: string | null;
            type?: string | null;
            typeSimple?: string | null;
            isOptional?: boolean;
            defaultValue?: unknown;
            constraintTypes?: string[] | null;
            bindingSourceId?: string | null;
            descriptorName?: string | null;
            summary?: string | null;
            description?: string | null;
            displayName?: string | null;
        };
        "Volo.Abp.Http.Modeling.PropertyApiDescriptionModel": {
            name?: string | null;
            jsonName?: string | null;
            type?: string | null;
            typeSimple?: string | null;
            isRequired?: boolean;
            /** Format: int32 */
            minLength?: number | null;
            /** Format: int32 */
            maxLength?: number | null;
            minimum?: string | null;
            maximum?: string | null;
            regex?: string | null;
            isNullable?: boolean;
            summary?: string | null;
            description?: string | null;
            displayName?: string | null;
        };
        "Volo.Abp.Http.Modeling.ReturnValueApiDescriptionModel": {
            type?: string | null;
            typeSimple?: string | null;
            summary?: string | null;
            contentTypes?: string[] | null;
            isRemoteStream?: boolean;
        };
        "Volo.Abp.Http.Modeling.TypeApiDescriptionModel": {
            baseType?: string | null;
            isEnum?: boolean;
            enumNames?: string[] | null;
            enumValues?: unknown[] | null;
            genericArguments?: string[] | null;
            properties?: components["schemas"]["Volo.Abp.Http.Modeling.PropertyApiDescriptionModel"][] | null;
            summary?: string | null;
            remarks?: string | null;
            description?: string | null;
            displayName?: string | null;
        };
        "Volo.Abp.Http.RemoteServiceErrorInfo": {
            code?: string | null;
            message?: string | null;
            details?: string | null;
            data?: {
                [key: string]: unknown;
            } | null;
            validationErrors?: components["schemas"]["Volo.Abp.Http.RemoteServiceValidationErrorInfo"][] | null;
        };
        "Volo.Abp.Http.RemoteServiceErrorResponse": {
            error?: components["schemas"]["Volo.Abp.Http.RemoteServiceErrorInfo"];
        };
        "Volo.Abp.Http.RemoteServiceValidationErrorInfo": {
            message?: string | null;
            members?: string[] | null;
        };
        "Volo.Abp.Localization.LanguageInfo": {
            cultureName?: string | null;
            uiCultureName?: string | null;
            displayName?: string | null;
            readonly twoLetterISOLanguageName?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "Volo.Abp.MultiTenancy.TenantUserSharingStrategy": 0 | 1;
        "Volo.Abp.NameValue": {
            name?: string | null;
            value?: string | null;
        };
        "Volo.Abp.SettingManagement.EmailSettingsDto": {
            smtpHost?: string | null;
            /** Format: int32 */
            smtpPort?: number;
            smtpUserName?: string | null;
            smtpPassword?: string | null;
            smtpDomain?: string | null;
            smtpEnableSsl?: boolean;
            smtpUseDefaultCredentials?: boolean;
            defaultFromAddress?: string | null;
            defaultFromDisplayName?: string | null;
        };
        "Volo.Abp.SettingManagement.SendTestEmailInput": {
            senderEmailAddress: string;
            targetEmailAddress: string;
            subject: string;
            body?: string | null;
        };
        "Volo.Abp.SettingManagement.UpdateEmailSettingsDto": {
            smtpHost?: string | null;
            /** Format: int32 */
            smtpPort?: number;
            smtpUserName?: string | null;
            /** Format: password */
            smtpPassword?: string | null;
            smtpDomain?: string | null;
            smtpEnableSsl?: boolean;
            smtpUseDefaultCredentials?: boolean;
            defaultFromAddress: string;
            defaultFromDisplayName: string;
        };
        "eCommerce.Address.AddressCandidateDto": {
            provinceCode?: string | null;
            provinceName?: string | null;
            wardCode?: string | null;
            wardName?: string | null;
            mappingKind?: string | null;
            coverageNote?: string | null;
            legalBasis?: string | null;
            /** Format: int32 */
            level?: number;
        };
        "eCommerce.Address.AddressInputSnapshot": {
            legacyProvinceCode?: string | null;
            legacyProvinceName?: string | null;
            legacyDistrictCode?: string | null;
            legacyDistrictName?: string | null;
            legacyWardCode?: string | null;
            legacyWardName?: string | null;
        };
        "eCommerce.Address.AddressMappingDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            importId?: string;
            /** Format: int32 */
            fromSchemaVersion?: number;
            /** Format: int32 */
            toSchemaVersion?: number;
            /** Format: int32 */
            fromLevel?: number;
            /** Format: int32 */
            toLevel?: number;
            fromCode?: string | null;
            toCode?: string | null;
            mappingKind?: string | null;
            coverageNote?: string | null;
            legalBasis?: string | null;
            isActive?: boolean;
            /** Format: uuid */
            supersededByImportId?: string | null;
        };
        "eCommerce.Address.AddressNormalizationResultDto": {
            status?: string | null;
            normalized?: components["schemas"]["eCommerce.Address.DiaChiSnapshotDto"];
            candidates?: components["schemas"]["eCommerce.Address.AddressCandidateDto"][] | null;
            reasonCode?: string | null;
            /** Format: int32 */
            schemaVersion?: number | null;
            /** Format: uuid */
            mappingImportId?: string | null;
        };
        "eCommerce.Address.AddressReviewDto": {
            /** Format: uuid */
            reviewLedgerId?: string;
            sourceEntityType?: string | null;
            /** Format: uuid */
            sourceEntityId?: string;
            status?: string | null;
            reasonCode?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
            /** Format: date-time */
            reviewDeadlineUtc?: string | null;
            inputSnapshot?: components["schemas"]["eCommerce.Address.AddressInputSnapshot"];
            rawText?: string | null;
            streetLine?: string | null;
            trangThaiChuoiTuDo?: string | null;
            trangThaiDiaChiNguon?: string | null;
            canNhapSoNhaDuong?: boolean;
            candidates?: components["schemas"]["eCommerce.Address.AddressCandidateDto"][] | null;
            /** Format: uuid */
            resultAddressId?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.AdministrativeLevel": 1 | 2 | 3;
        "eCommerce.Address.AdministrativeUnitDto": {
            /** Format: uuid */
            id?: string;
            /** Format: int32 */
            schemaVersion?: number;
            level?: components["schemas"]["eCommerce.Address.AdministrativeLevel"];
            code?: string | null;
            name?: string | null;
            parentCode?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Address.Carrier.AdministrativeUnitContractDto": {
            /** Format: uuid */
            id?: string;
            /** Format: int32 */
            schemaVersion?: number;
            /** Format: int32 */
            level?: number;
            code?: string | null;
            name?: string | null;
            parentCode?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Address.Carrier.CarrierAddressCodeResultDto": {
            mapping?: components["schemas"]["eCommerce.Address.Carrier.CarrierAddressMappingContractDto"];
            unit?: components["schemas"]["eCommerce.Address.Carrier.AdministrativeUnitContractDto"];
        };
        "eCommerce.Address.Carrier.CarrierAddressMappingContractDto": {
            /** Format: uuid */
            id?: string;
            carrierCode?: string | null;
            carrierLevel?: string | null;
            carrierAddressCode?: string | null;
            carrierAddressName?: string | null;
            /** Format: uuid */
            ourAdministrativeUnitId?: string;
            /** Format: int32 */
            matchMethod?: number;
            /** Format: int32 */
            status?: number;
            /** Format: date-time */
            syncedAtUtc?: string;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.Carrier.CarrierAddressSyncOutcome": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.Carrier.CarrierMappingStatus": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.Carrier.CarrierMatchMethod": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.Carrier.LoaiSaiLech": 0 | 1 | 2;
        "eCommerce.Address.Carrier.ResolveCarrierAddressCodeRequest": {
            carrierCode?: string | null;
            /** Format: uuid */
            ourAdministrativeUnitId?: string;
        };
        "eCommerce.Address.CarrierAddressMappingDto": {
            /** Format: uuid */
            id?: string;
            carrierCode?: string | null;
            carrierLevel?: string | null;
            carrierAddressCode?: string | null;
            carrierAddressName?: string | null;
            /** Format: uuid */
            ourAdministrativeUnitId?: string;
            matchMethod?: components["schemas"]["eCommerce.Address.Carrier.CarrierMatchMethod"];
            status?: components["schemas"]["eCommerce.Address.Carrier.CarrierMappingStatus"];
            /** Format: date-time */
            syncedAtUtc?: string;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.CatalogSyncOutcome": 0 | 1 | 2;
        "eCommerce.Address.CatalogSyncRunDto": {
            /** Format: uuid */
            id?: string;
            /** Format: int32 */
            schemaVersion?: number;
            trigger?: components["schemas"]["eCommerce.Address.CatalogSyncTrigger"];
            sourceName?: string | null;
            sourceHash?: string | null;
            /** Format: date-time */
            startedAtUtc?: string;
            /** Format: date-time */
            importedAtUtc?: string;
            importedBy?: string | null;
            outcome?: components["schemas"]["eCommerce.Address.CatalogSyncOutcome"];
            errorCode?: string | null;
            /** Format: int32 */
            soThemMoi?: number;
            /** Format: int32 */
            soDoiTen?: number;
            /** Format: int32 */
            soMoLai?: number;
            /** Format: int32 */
            soDong?: number;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Address.CatalogSyncTrigger": 0 | 1;
        "eCommerce.Address.ChuanHoaInput": {
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            xaCode?: string | null;
            huyenCode?: string | null;
            soNhaDuong?: string | null;
        };
        "eCommerce.Address.ConfirmAddressReviewDto": {
            /** Format: uuid */
            reviewLedgerId?: string;
            chosenWardCode?: string | null;
            chosenProvinceCode?: string | null;
            streetLine?: string | null;
        };
        "eCommerce.Address.DiaChiChoDuyetDto": {
            /** Format: uuid */
            addressId?: string;
            trangThai?: string | null;
            /** Format: int32 */
            schemaVersion?: number;
            diaChiDayDu?: string | null;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Address.DiaChiDto": {
            /** Format: uuid */
            addressId?: string;
            trangThai?: string | null;
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            tenTinh?: string | null;
            huyenCode?: string | null;
            tenHuyen?: string | null;
            xaCode?: string | null;
            tenXa?: string | null;
            soNhaDuong?: string | null;
            diaChiDayDu?: string | null;
            contentHash?: string | null;
            nguonTao?: string | null;
            /** Format: date-time */
            normalizedAtUtc?: string | null;
            /** Format: date-time */
            xacMinhLucUtc?: string | null;
            /** Format: date-time */
            creationTime?: string;
            coDungDuoc?: boolean;
        };
        "eCommerce.Address.DiaChiSnapshotDto": {
            /** Format: uuid */
            addressId?: string;
            trangThai?: string | null;
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            tenTinh?: string | null;
            huyenCode?: string | null;
            tenHuyen?: string | null;
            xaCode?: string | null;
            tenXa?: string | null;
            soNhaDuong?: string | null;
            diaChiDayDu?: string | null;
            /** Format: date-time */
            normalizedAtUtc?: string | null;
            coDungDuoc?: boolean;
        };
        "eCommerce.Address.ImportDatasetInput": {
            /** Format: int32 */
            schemaVersion?: number;
            sourceName?: string | null;
            rows?: components["schemas"]["eCommerce.Address.ImportUnitRow"][] | null;
        };
        "eCommerce.Address.ImportUnitMappingsDto": {
            sourceName: string;
            legalBasis: string;
            /** Format: date */
            effectiveFrom?: string;
            fileSha256: string;
            contentBase64: string;
        };
        "eCommerce.Address.ImportUnitRow": {
            level?: components["schemas"]["eCommerce.Address.AdministrativeLevel"];
            code?: string | null;
            name?: string | null;
            parentCode?: string | null;
        };
        "eCommerce.Address.KetQuaTraMaHangDto": {
            anhXa?: components["schemas"]["eCommerce.Address.CarrierAddressMappingDto"];
            donVi?: components["schemas"]["eCommerce.Address.AdministrativeUnitDto"];
        };
        "eCommerce.Address.MaXaHaiPhienBanDto": {
            /** Format: int32 */
            schemaVersion?: number;
            donVi?: components["schemas"]["eCommerce.Address.AdministrativeUnitDto"];
        };
        "eCommerce.Address.NormalizeAddressDto": {
            rawText?: string | null;
            legacyProvinceCode?: string | null;
            legacyDistrictCode?: string | null;
            legacyWardCode?: string | null;
            streetLine?: string | null;
            sourceEntityType: string;
            /** Format: uuid */
            sourceEntityId?: string;
        };
        "eCommerce.Address.PhatHienSaiLechRequest": {
            carrierCode?: string | null;
            danhMucMoi?: {
                [key: string]: string;
            } | null;
        };
        "eCommerce.Address.RejectAddressReviewDto": {
            /** Format: uuid */
            reviewLedgerId?: string;
            reason: string;
        };
        "eCommerce.Address.ReviewWardDto": {
            code?: string | null;
            name?: string | null;
            parentCode?: string | null;
        };
        "eCommerce.Address.SaiLechDto": {
            loai?: components["schemas"]["eCommerce.Address.Carrier.LoaiSaiLech"];
            carrierAddressCode?: string | null;
            moTa?: string | null;
        };
        "eCommerce.Address.TaoDiaChiInput": {
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            xaCode?: string | null;
            huyenCode?: string | null;
            soNhaDuong?: string | null;
            diaChiDayDuTho?: string | null;
            nguonTao?: string | null;
        };
        "eCommerce.Address.TraDonViRequest": {
            /** Format: int32 */
            schemaVersion?: number;
            level?: components["schemas"]["eCommerce.Address.AdministrativeLevel"];
            code?: string | null;
        };
        "eCommerce.Address.TraMaHangRequest": {
            carrierCode?: string | null;
            carrierAddressCode?: string | null;
        };
        "eCommerce.Address.UnitMappingImportDto": {
            /** Format: uuid */
            id?: string;
            sourceName?: string | null;
            sourceHash?: string | null;
            legalBasis?: string | null;
            /** Format: date */
            effectiveFrom?: string;
            /** Format: date-time */
            importedAtUtc?: string;
            importedBy?: string | null;
            outcome?: string | null;
            errorCode?: string | null;
            /** Format: int32 */
            soNhomMoi?: number;
            /** Format: int32 */
            soNhomThayThe?: number;
            /** Format: int32 */
            soNhomGiuNguyen?: number;
            /** Format: int32 */
            soDongThem?: number;
            /** Format: int32 */
            soDongNgungHieuLuc?: number;
            /** Format: int32 */
            soDongKhongConHieuLuc?: number;
        };
        "eCommerce.Address.UnmappedCarrierCodeDto": {
            carrierLevel?: string | null;
            carrierAddressCode?: string | null;
            carrierAddressName?: string | null;
        };
        "eCommerce.Address.UnmappedCodesResultDto": {
            items?: components["schemas"]["eCommerce.Address.UnmappedCarrierCodeDto"][] | null;
            /** Format: int32 */
            totalCount?: number;
            /** Format: uuid */
            syncRunId?: string | null;
            /** Format: date-time */
            finishedAtUtc?: string | null;
            latestRunOutcome?: components["schemas"]["eCommerce.Address.Carrier.CarrierAddressSyncOutcome"];
        };
        "eCommerce.Address.XacMinhDiaChiRequest": {
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            xaCode?: string | null;
        };
        "eCommerce.Address.XacMinhDiaChiResult": {
            hopLe?: boolean;
            errorCode?: string | null;
            thongDiep?: string | null;
            tinh?: components["schemas"]["eCommerce.Address.AdministrativeUnitDto"];
            xa?: components["schemas"]["eCommerce.Address.AdministrativeUnitDto"];
        };
        "eCommerce.Application.Contracts.Checkout.CheckoutInput": {
            channelCode: string;
            /** Format: uuid */
            channelShopId?: string | null;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: uuid */
            warehouseId: string;
            items: components["schemas"]["eCommerce.Application.Contracts.Checkout.DongCheckoutDto"][];
            /** Format: double */
            orderDiscount?: number;
            /** Format: double */
            orderFee?: number;
            voucherCode?: string | null;
            /** Format: int32 */
            ttlPhut?: number | null;
            idempotencyKey: string;
            /** Format: date-time */
            at?: string | null;
        };
        "eCommerce.Application.Contracts.Checkout.DongCheckoutDto": {
            sku: string;
            /** Format: int32 */
            quantity?: number;
            /** Format: double */
            taxRate?: number;
            /** Format: double */
            listPrice?: number | null;
        };
        "eCommerce.Application.Contracts.Checkout.KetQuaCheckoutDto": {
            tien?: components["schemas"]["eCommerce.Pricing.Dtos.GioTinhTienDto"];
            reservationIds?: string[] | null;
            /** Format: date-time */
            expiresAtUtc?: string;
            laKetQuaDaCo?: boolean;
            /** Format: uuid */
            voucherRedemptionId?: string | null;
            /** Format: double */
            voucherDiscountTotal?: number | null;
            /** Format: date-time */
            voucherExpiresAtUtc?: string | null;
            voucherReasonCode?: string | null;
        };
        "eCommerce.Application.Contracts.Inventory.ChinhSachHanMucDto": {
            donVi?: string | null;
            hanhDong?: string | null;
            phamVi?: string | null;
            /** Format: double */
            giaTriMacDinh?: number;
            nguongDoiSoatDonVi?: string | null;
            /** Format: double */
            nguongDoiSoatGiaTri?: number;
            nguongDoiSoatHanhDong?: string | null;
            settingKhongHopLe?: string[] | null;
            ghiChu?: string[] | null;
            /** Format: int32 */
            luuTruDoiSoatSoNgay?: number;
            luuTruDoiSoatHopLe?: boolean;
        };
        "eCommerce.Application.Contracts.Inventory.CreateStockDocumentDto": {
            number: string;
            type?: components["schemas"]["eCommerce.Inventory.StockDocumentType"];
            mode?: components["schemas"]["eCommerce.Inventory.StockDocumentMode"];
            /** Format: uuid */
            warehouseId: string;
            /** Format: uuid */
            toWarehouseId?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string | null;
            note?: string | null;
            counterpartyType?: components["schemas"]["eCommerce.Inventory.StockCounterpartyType"];
            /** Format: uuid */
            counterpartyId?: string | null;
            refType?: string | null;
            refId?: string | null;
            /** Format: double */
            discountAmount?: number | null;
            /** Format: double */
            paidAmount?: number | null;
            idempotencyKey?: string | null;
            lines: components["schemas"]["eCommerce.Application.Contracts.Inventory.CreateStockDocumentLineDto"][];
        };
        "eCommerce.Application.Contracts.Inventory.CreateStockDocumentLineDto": {
            sku: string;
            /** Format: double */
            quantity?: number;
            /** Format: uuid */
            unitId?: string | null;
            /** Format: double */
            vatPercent?: number | null;
            /** Format: uuid */
            batchId?: string | null;
            imeiSerials?: string | null;
            /** Format: double */
            unitPrice?: number | null;
        };
        "eCommerce.Application.Contracts.Inventory.CreateWarehouseDto": {
            code: string;
            name: string;
            address?: string | null;
        };
        "eCommerce.Application.Contracts.Inventory.DatHanMucKenhInput": {
            channelCode: string;
            /** Format: uuid */
            warehouseId?: string | null;
            /** Format: double */
            giaTri?: number;
            hanhDong?: string | null;
            donVi?: string | null;
        };
        "eCommerce.Application.Contracts.Inventory.DoiChinhSachInput": {
            donViHanMuc?: string | null;
            hanhDongHanMuc?: string | null;
            phamViHanMuc?: string | null;
            /** Format: double */
            giaTriMacDinh?: number | null;
            nguongDoiSoatDonVi?: string | null;
            /** Format: double */
            nguongDoiSoatGiaTri?: number | null;
            nguongDoiSoatHanhDong?: string | null;
            /** Format: int32 */
            luuTruDoiSoatSoNgay?: number | null;
        };
        "eCommerce.Application.Contracts.Inventory.GiuChoInput": {
            /** Format: uuid */
            warehouseId: string;
            sku: string;
            /** Format: int32 */
            quantity?: number;
            /** Format: int32 */
            ttlPhut?: number | null;
            referenceType?: string | null;
            referenceId?: string | null;
            channelCode?: string | null;
            /** Format: date-time */
            at?: string | null;
        };
        "eCommerce.Application.Contracts.Inventory.HanMucKenhDto": {
            /** Format: uuid */
            id?: string;
            channelCode?: string | null;
            /** Format: uuid */
            warehouseId?: string | null;
            warehouseCode?: string | null;
            warehouseName?: string | null;
            /** Format: double */
            giaTri?: number;
            hanhDong?: string | null;
            donVi?: string | null;
            readonly dangTat?: boolean;
            /** Format: date-time */
            creationTime?: string;
            /** Format: date-time */
            lastModificationTime?: string | null;
        };
        "eCommerce.Application.Contracts.Inventory.KenhKhaDungDto": {
            code?: string | null;
            name?: string | null;
            holdsInventory?: boolean;
            isActive?: boolean;
            /** Format: int32 */
            soDongHanMuc?: number;
        };
        "eCommerce.Application.Contracts.Inventory.KetQuaChotDto": {
            referenceId?: string | null;
            /** Format: int32 */
            soLuotDaChot?: number;
        };
        "eCommerce.Application.Contracts.Inventory.KetQuaDoiSoatDto": {
            /** Format: int32 */
            soCapDaKiem?: number;
            /** Format: int32 */
            soCapLech?: number;
            cacLech?: components["schemas"]["eCommerce.Application.Contracts.Inventory.LechTonKhoDto"][] | null;
        };
        "eCommerce.Application.Contracts.Inventory.KetQuaNhaChoHetHanDto": {
            /** Format: int32 */
            soLuotDaNha?: number;
        };
        "eCommerce.Application.Contracts.Inventory.KhoKhaDungDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            isActive?: boolean;
            /** Format: int32 */
            soDongHanMuc?: number;
        };
        "eCommerce.Application.Contracts.Inventory.LechTonKhoDto": {
            /** Format: uuid */
            warehouseId?: string;
            sku?: string | null;
            /** Format: double */
            onHand?: number;
            /** Format: double */
            tongSoCai?: number;
            /** Format: double */
            chenhLech?: number;
        };
        "eCommerce.Application.Contracts.Inventory.PostStockDocumentResultDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            status?: string | null;
            /** Format: int32 */
            postedEntries?: number;
        };
        "eCommerce.Application.Contracts.Inventory.StockBalanceDto": {
            /** Format: uuid */
            warehouseId?: string;
            warehouseCode?: string | null;
            warehouseName?: string | null;
            sku?: string | null;
            /** Format: double */
            onHand?: number;
            /** Format: double */
            reserved?: number;
            /** Format: double */
            transferring?: number;
            /** Format: double */
            shipping?: number;
            /** Format: double */
            holding?: number;
            /** Format: double */
            damaged?: number;
            /** Format: double */
            warranty?: number;
            /** Format: double */
            warrantyHolding?: number;
            /** Format: double */
            preOrder?: number;
            /** Format: double */
            waitingInbound?: number;
            /** Format: double */
            inWarehouse?: number;
            /** Format: double */
            available?: number;
        };
        "eCommerce.Application.Contracts.Inventory.StockDocumentDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            type?: string | null;
            status?: string | null;
            /** Format: uuid */
            warehouseId?: string;
            /** Format: uuid */
            toWarehouseId?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
            note?: string | null;
            direction?: string | null;
            mode?: string | null;
            counterpartyType?: string | null;
            /** Format: uuid */
            counterpartyId?: string | null;
            refType?: string | null;
            refId?: string | null;
            /** Format: double */
            discountAmount?: number | null;
            /** Format: double */
            paidAmount?: number | null;
            idempotencyKey?: string | null;
            /** Format: int32 */
            lineCount?: number;
            /** Format: double */
            totalAmount?: number | null;
            /** Format: double */
            totalVat?: number | null;
            /** Format: double */
            totalPayment?: number | null;
        };
        "eCommerce.Application.Contracts.Inventory.StockDocumentLineDto": {
            /** Format: uuid */
            id?: string;
            sku?: string | null;
            /** Format: double */
            quantity?: number;
            /** Format: uuid */
            unitId?: string | null;
            /** Format: double */
            vatPercent?: number | null;
            /** Format: uuid */
            batchId?: string | null;
            imeiSerials?: string | null;
            /** Format: double */
            unitPrice?: number | null;
            /** Format: double */
            amount?: number | null;
            /** Format: double */
            vatAmount?: number | null;
        };
        "eCommerce.Application.Contracts.Inventory.StockReservationDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            warehouseId?: string;
            sku?: string | null;
            /** Format: int32 */
            quantity?: number;
            status?: string | null;
            /** Format: date-time */
            expiresAtUtc?: string;
            referenceType?: string | null;
            referenceId?: string | null;
            /** Format: date-time */
            releasedAtUtc?: string | null;
        };
        "eCommerce.Application.Contracts.Inventory.TonKhoDto": {
            /** Format: uuid */
            warehouseId?: string;
            warehouseCode?: string | null;
            warehouseName?: string | null;
            sku?: string | null;
            /** Format: double */
            onHand?: number;
            /** Format: double */
            reserved?: number;
            /** Format: double */
            available?: number;
        };
        "eCommerce.Application.Contracts.Inventory.WarehouseDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            address?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Application.Contracts.Pos.CashSessionDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            /** Format: uuid */
            warehouseId?: string;
            /** Format: uuid */
            cashierId?: string | null;
            status?: string | null;
            /** Format: double */
            openingCash?: number;
            /** Format: date-time */
            openedAtUtc?: string;
            /** Format: date-time */
            closedAtUtc?: string | null;
            /** Format: uuid */
            closedBy?: string | null;
            /** Format: double */
            cashRevenue?: number;
            /** Format: double */
            cashRefund?: number;
            /** Format: double */
            otherExpense?: number;
            /** Format: double */
            expectedCash?: number;
            /** Format: double */
            handoverCash?: number;
            /** Format: double */
            variance?: number;
            /** Format: int32 */
            billCount?: number;
            note?: string | null;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Application.Contracts.Pos.CloseCashSessionDto": {
            /** Format: double */
            handoverCash?: number;
            /** Format: double */
            otherExpense?: number;
            note?: string | null;
        };
        "eCommerce.Application.Contracts.Pos.CreateRetailBillDto": {
            /** Format: uuid */
            clientBillId: string;
            /** Format: uuid */
            warehouseId: string;
            /** Format: uuid */
            cashSessionId?: string | null;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: uuid */
            saleStaffId?: string | null;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            pointsUsed?: number;
            /** Format: double */
            pointsEarned?: number;
            /** Format: double */
            customerGivenAmount?: number;
            /** Format: date-time */
            dueDateUtc?: string | null;
            note?: string | null;
            lines: components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillLineDto"][];
            payments?: components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailBillPaymentDto"][] | null;
        };
        "eCommerce.Application.Contracts.Pos.CreateRetailBillLineDto": {
            sku: string;
            /** Format: double */
            quantity?: number;
            /** Format: double */
            unitPrice?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            vatPercent?: number | null;
            productName?: string | null;
        };
        "eCommerce.Application.Contracts.Pos.CreateRetailBillPaymentDto": {
            method?: components["schemas"]["eCommerce.Pos.RetailPaymentMethod"];
            /** Format: double */
            amount?: number;
            referenceCode?: string | null;
            note?: string | null;
        };
        "eCommerce.Application.Contracts.Pos.CreateRetailBillResultDto": {
            bill?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillDto"];
            alreadyExisted?: boolean;
        };
        "eCommerce.Application.Contracts.Pos.CreateRetailReturnDto": {
            /** Format: uuid */
            retailBillId: string;
            /** Format: double */
            returnFeeAmount?: number;
            refundMethod?: components["schemas"]["eCommerce.Pos.RetailPaymentMethod"];
            /** Format: double */
            pointsReversed?: number;
            note?: string | null;
            lines: components["schemas"]["eCommerce.Application.Contracts.Pos.CreateRetailReturnLineDto"][];
        };
        "eCommerce.Application.Contracts.Pos.CreateRetailReturnLineDto": {
            sku: string;
            /** Format: double */
            quantity?: number;
        };
        "eCommerce.Application.Contracts.Pos.OpenCashSessionDto": {
            /** Format: uuid */
            warehouseId: string;
            /** Format: double */
            openingCash?: number;
        };
        "eCommerce.Application.Contracts.Pos.RetailBillDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            /** Format: uuid */
            clientBillId?: string;
            /** Format: uuid */
            warehouseId?: string;
            /** Format: uuid */
            cashSessionId?: string;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: uuid */
            saleStaffId?: string | null;
            status?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: double */
            lineDiscountTotal?: number;
            /** Format: double */
            discountTotal?: number;
            /** Format: double */
            vatTotal?: number;
            /** Format: double */
            pointsUsed?: number;
            /** Format: double */
            pointsUsedAmount?: number;
            /** Format: double */
            pointsEarned?: number;
            /** Format: double */
            totalPayment?: number;
            /** Format: double */
            paidAmount?: number;
            /** Format: double */
            changeAmount?: number;
            /** Format: double */
            debtAmount?: number;
            /** Format: double */
            customerGivenAmount?: number;
            /** Format: date-time */
            dueDateUtc?: string | null;
            note?: string | null;
            /** Format: uuid */
            stockDocumentId?: string | null;
            /** Format: date-time */
            voidedAtUtc?: string | null;
            /** Format: uuid */
            voidedBy?: string | null;
            voidReason?: string | null;
            /** Format: uuid */
            voidStockDocumentId?: string | null;
            cashSessionClosed?: boolean;
            /** Format: date-time */
            creationTime?: string;
            lines?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillLineDto"][] | null;
            payments?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillPaymentDto"][] | null;
            paymentMethods?: string[] | null;
        };
        "eCommerce.Application.Contracts.Pos.RetailBillLineDto": {
            /** Format: uuid */
            id?: string;
            sku?: string | null;
            productName?: string | null;
            /** Format: double */
            quantity?: number;
            /** Format: double */
            unitPrice?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            vatPercent?: number | null;
            /** Format: double */
            amount?: number;
            /** Format: double */
            vatAmount?: number | null;
            /** Format: double */
            returnedQuantity?: number;
        };
        "eCommerce.Application.Contracts.Pos.RetailBillPaymentDto": {
            /** Format: uuid */
            id?: string;
            method?: string | null;
            /** Format: double */
            amount?: number;
            referenceCode?: string | null;
            note?: string | null;
        };
        "eCommerce.Application.Contracts.Pos.RetailReturnDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            /** Format: uuid */
            retailBillId?: string;
            retailBillNumber?: string | null;
            /** Format: uuid */
            warehouseId?: string;
            /** Format: uuid */
            cashSessionId?: string | null;
            /** Format: uuid */
            customerId?: string | null;
            status?: string | null;
            /** Format: double */
            goodsAmount?: number;
            /** Format: double */
            returnFeeAmount?: number;
            /** Format: double */
            debtReductionAmount?: number;
            /** Format: double */
            refundAmount?: number;
            refundMethod?: string | null;
            /** Format: double */
            pointsReversed?: number;
            note?: string | null;
            /** Format: uuid */
            stockDocumentId?: string | null;
            /** Format: date-time */
            creationTime?: string;
            lines?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailReturnLineDto"][] | null;
        };
        "eCommerce.Application.Contracts.Pos.RetailReturnLineDto": {
            /** Format: uuid */
            id?: string;
            sku?: string | null;
            /** Format: double */
            quantity?: number;
            /** Format: double */
            unitPriceSnapshot?: number;
            /** Format: double */
            refundAmount?: number;
        };
        "eCommerce.Application.Contracts.Pos.VoidRetailBillDto": {
            reason: string;
        };
        "eCommerce.Application.Contracts.Pos.VoidRetailBillResultDto": {
            bill?: components["schemas"]["eCommerce.Application.Contracts.Pos.RetailBillDto"];
            voided?: boolean;
        };
        "eCommerce.Application.Contracts.Sales.ApproveReturnDto": {
            /** Format: uuid */
            orderId?: string;
            approve?: boolean;
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            reasonText?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.CancelOrderByStatusDto": {
            /** Format: uuid */
            orderId?: string;
            cancelledBy?: components["schemas"]["eCommerce.FulfillmentStatus"];
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            businessReason?: components["schemas"]["eCommerce.OrderReasonCode"];
            reasonText?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.CancelOrderDto": {
            /** Format: uuid */
            orderId?: string;
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            reasonText?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.ChangeFulfillmentStatusDto": {
            /** Format: uuid */
            orderId?: string;
            toStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            reasonText?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.ChangeReconciliationStatusDto": {
            /** Format: uuid */
            orderId?: string;
            toStatus?: components["schemas"]["eCommerce.ReconciliationStatus"];
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            reasonText?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.DonHangDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            channelCode?: string | null;
            status?: string | null;
            currency?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: double */
            discountTotal?: number;
            /** Format: double */
            taxTotal?: number;
            /** Format: double */
            shippingTotal?: number;
            /** Format: double */
            grandTotal?: number;
            /** Format: int32 */
            lineCount?: number;
            /** Format: double */
            totalTuSoGiaiTrinh?: number;
            checkoutIdempotencyKey?: string | null;
            fulfillmentStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
            paymentStatus?: components["schemas"]["eCommerce.PaymentStatus"];
            reconciliationStatus?: components["schemas"]["eCommerce.ReconciliationStatus"];
            returnStatus?: components["schemas"]["eCommerce.ReturnStatus"];
            isCancelled?: boolean;
            /** Format: int64 */
            fulfillmentVersion?: number;
            /** Format: int64 */
            paymentVersion?: number;
            /** Format: int64 */
            reconciliationVersion?: number;
            /** Format: int64 */
            closureVersion?: number;
            /** Format: int64 */
            rowVersion?: number;
        };
        "eCommerce.Application.Contracts.Sales.OrderDetailDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            channelCode?: string | null;
            type?: components["schemas"]["eCommerce.OrderType"];
            source?: components["schemas"]["eCommerce.OrderSource"];
            fulfillmentStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
            paymentStatus?: components["schemas"]["eCommerce.PaymentStatus"];
            reconciliationStatus?: components["schemas"]["eCommerce.ReconciliationStatus"];
            returnStatus?: components["schemas"]["eCommerce.ReturnStatus"];
            derivedStatus?: components["schemas"]["eCommerce.OrderStatus"];
            statusLabel?: string | null;
            isCancelled?: boolean;
            /** Format: double */
            grandTotal?: number;
            /** Format: double */
            codAmount?: number | null;
            /** Format: int32 */
            lineCount?: number;
            /** Format: uuid */
            warehouseId?: string | null;
            carrierCode?: string | null;
            trackingNumber?: string | null;
            reasonCode?: components["schemas"]["eCommerce.OrderReasonCode"];
            /** Format: date-time */
            creationTime?: string;
            currency?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: double */
            discountTotal?: number;
            /** Format: double */
            taxTotal?: number;
            /** Format: double */
            shippingTotal?: number;
            /** Format: double */
            shippingFeeCustomer?: number | null;
            /** Format: double */
            shippingFeeActual?: number | null;
            /** Format: int32 */
            weightGram?: number | null;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: uuid */
            saleStaffId?: string | null;
            /** Format: uuid */
            packerId?: string | null;
            externalOrderId?: string | null;
            checkoutIdempotencyKey?: string | null;
            note?: string | null;
            /** Format: int64 */
            rowVersion?: number;
            /** Format: int64 */
            fulfillmentVersion?: number;
            /** Format: int64 */
            paymentVersion?: number;
            /** Format: int64 */
            reconciliationVersion?: number;
            /** Format: int64 */
            closureVersion?: number;
            allowedTransitions?: components["schemas"]["eCommerce.FulfillmentStatus"][] | null;
            canCancel?: boolean;
            lines?: components["schemas"]["eCommerce.Application.Contracts.Sales.OrderLineItemDto"][] | null;
        };
        "eCommerce.Application.Contracts.Sales.OrderLineItemDto": {
            /** Format: uuid */
            id?: string;
            sku?: string | null;
            /** Format: uuid */
            productId?: string | null;
            /** Format: int32 */
            quantity?: number;
            /** Format: int32 */
            returnedQuantity?: number;
            /** Format: double */
            unitPrice?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            lineTotal?: number;
        };
        "eCommerce.Application.Contracts.Sales.OrderListItemDto": {
            /** Format: uuid */
            id?: string;
            number?: string | null;
            channelCode?: string | null;
            type?: components["schemas"]["eCommerce.OrderType"];
            source?: components["schemas"]["eCommerce.OrderSource"];
            fulfillmentStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
            paymentStatus?: components["schemas"]["eCommerce.PaymentStatus"];
            reconciliationStatus?: components["schemas"]["eCommerce.ReconciliationStatus"];
            returnStatus?: components["schemas"]["eCommerce.ReturnStatus"];
            derivedStatus?: components["schemas"]["eCommerce.OrderStatus"];
            statusLabel?: string | null;
            isCancelled?: boolean;
            /** Format: double */
            grandTotal?: number;
            /** Format: double */
            codAmount?: number | null;
            /** Format: int32 */
            lineCount?: number;
            /** Format: uuid */
            warehouseId?: string | null;
            carrierCode?: string | null;
            trackingNumber?: string | null;
            reasonCode?: components["schemas"]["eCommerce.OrderReasonCode"];
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Application.Contracts.Sales.OrderStatusDto": {
            /** Format: uuid */
            orderId?: string;
            fulfillmentStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
            paymentStatus?: components["schemas"]["eCommerce.PaymentStatus"];
            reconciliationStatus?: components["schemas"]["eCommerce.ReconciliationStatus"];
            returnStatus?: components["schemas"]["eCommerce.ReturnStatus"];
            isCancelled?: boolean;
            derivedStatus?: components["schemas"]["eCommerce.OrderStatus"];
            statusLabel?: string | null;
            stockEffect?: string | null;
            /** Format: int32 */
            stockAffectedLines?: number;
            warning?: string | null;
            /** Format: int64 */
            fulfillmentVersion?: number;
            /** Format: int64 */
            paymentVersion?: number;
            /** Format: int64 */
            reconciliationVersion?: number;
            /** Format: int64 */
            closureVersion?: number;
            /** Format: uuid */
            historyEntryId?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.OrderStatusHistoryDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            orderId?: string;
            axis?: string | null;
            /** Format: int32 */
            fromStatus?: number;
            /** Format: int32 */
            toStatus?: number;
            actorType?: string | null;
            /** Format: uuid */
            actorId?: string | null;
            reasonCode?: string | null;
            reasonText?: string | null;
            correlationId?: string | null;
            /** Format: int64 */
            versionAfter?: number;
            /** Format: date-time */
            occurredAtUtc?: string;
        };
        "eCommerce.Application.Contracts.Sales.OrderTabCountsDto": {
            /** Format: int32 */
            total?: number;
            tabs?: components["schemas"]["eCommerce.Application.Contracts.Sales.OrderTabDto"][] | null;
        };
        "eCommerce.Application.Contracts.Sales.OrderTabDto": {
            key?: string | null;
            label?: string | null;
            /** Format: int32 */
            count?: number;
        };
        "eCommerce.Application.Contracts.Sales.PhanBoKenhDto": {
            channelCode?: string | null;
            sku?: string | null;
            /** Format: double */
            daBan?: number;
            /** Format: double */
            dangGiu?: number;
            /** Format: double */
            daTra?: number;
            dangGiuTheoKho?: {
                [key: string]: number;
            } | null;
        };
        "eCommerce.Application.Contracts.Sales.RequestReturnDto": {
            /** Format: uuid */
            orderId?: string;
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            reasonText?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.TaoDonTuCheckoutInput": {
            checkoutIdempotencyKey: string;
            number: string;
            channelCode: string;
            /** Format: uuid */
            channelShopId?: string | null;
            /** Format: uuid */
            customerId?: string | null;
            note?: string | null;
            /** Format: uuid */
            voucherRedemptionId?: string | null;
            voucherCode?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.TraHangInput": {
            /** Format: uuid */
            warehouseId: string;
            lines?: components["schemas"]["eCommerce.Application.Contracts.Sales.TraHangLineDto"][] | null;
            /** Format: date-time */
            at?: string | null;
        };
        "eCommerce.Application.Contracts.Sales.TraHangLineDto": {
            sku: string;
            /** Format: int32 */
            quantity?: number;
        };
        "eCommerce.Catalog.Dtos.AddAttributeValueDto": {
            value: string;
            /** Format: int32 */
            sortOrder?: number;
        };
        "eCommerce.Catalog.Dtos.AssignProductDto": {
            /** Format: uuid */
            productId: string;
            isPrimary?: boolean;
            /** Format: int32 */
            sortOrder?: number;
        };
        "eCommerce.Catalog.Dtos.BrandDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            slug?: string | null;
            description?: string | null;
            logoUrl?: string | null;
            isActive?: boolean;
            /** Format: int32 */
            sortOrder?: number;
        };
        "eCommerce.Catalog.Dtos.CatalogAttributeDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            usage?: string | null;
            isActive?: boolean;
            values?: components["schemas"]["eCommerce.Catalog.Dtos.CatalogAttributeValueDto"][] | null;
        };
        "eCommerce.Catalog.Dtos.CatalogAttributeValueDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            attributeId?: string;
            value?: string | null;
            /** Format: int32 */
            sortOrder?: number;
            isActive?: boolean;
        };
        "eCommerce.Catalog.Dtos.CategoryDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            parentId?: string | null;
            code?: string | null;
            name?: string | null;
            slug?: string | null;
            path?: string | null;
            /** Format: int32 */
            level?: number;
            /** Format: int32 */
            sortOrder?: number;
            isActive?: boolean;
            /** Format: int32 */
            maxVariantCombinations?: number | null;
            children?: components["schemas"]["eCommerce.Catalog.Dtos.CategoryDto"][] | null;
        };
        "eCommerce.Catalog.Dtos.CreateBrandDto": {
            code: string;
            name: string;
            slug?: string | null;
            description?: string | null;
            logoUrl?: string | null;
            /** Format: int32 */
            sortOrder?: number;
        };
        "eCommerce.Catalog.Dtos.CreateCatalogAttributeDto": {
            code: string;
            name: string;
            usage?: components["schemas"]["eCommerce.CatalogAttributeUsage"];
        };
        "eCommerce.Catalog.Dtos.CreateCategoryDto": {
            code: string;
            name: string;
            slug?: string | null;
            /** Format: uuid */
            parentId?: string | null;
            /** Format: int32 */
            sortOrder?: number;
            /** Format: int32 */
            maxVariantCombinations?: number | null;
        };
        "eCommerce.Catalog.Dtos.CreateProductDto": {
            code: string;
            name: string;
            slug?: string | null;
            description?: string | null;
            /** Format: uuid */
            brandId?: string | null;
            type?: components["schemas"]["eCommerce.ProductType"];
            /** Format: uuid */
            parentId?: string | null;
            /** Format: double */
            vatPercent?: number | null;
            vatMode?: components["schemas"]["eCommerce.VatMode"];
            /** Format: int32 */
            weightGram?: number | null;
            /** Format: int32 */
            warrantyMonths?: number | null;
            /** Format: int32 */
            storageTimeDays?: number | null;
            isHot?: boolean;
            isNew?: boolean;
            externalId?: string | null;
            units?: components["schemas"]["eCommerce.Catalog.Dtos.CreateProductUnitDto"][] | null;
        };
        "eCommerce.Catalog.Dtos.CreateProductUnitDto": {
            name: string;
            /** Format: double */
            conversionFactor?: number;
            barcode?: string | null;
            isBase?: boolean;
            /** Format: double */
            salePrice?: number;
            /** Format: double */
            importPrice?: number | null;
            /** Format: double */
            wholesalePrice?: number | null;
            /** Format: double */
            oldPrice?: number | null;
        };
        "eCommerce.Catalog.Dtos.CreateVariantDto": {
            sku: string;
            /** Format: double */
            price?: number;
            /** Format: double */
            compareAtPrice?: number | null;
            barcode?: string | null;
            /** Format: int32 */
            weightInGrams?: number | null;
        };
        "eCommerce.Catalog.Dtos.DatHienThiKenhInput": {
            channelCode: string;
            trangThai: string;
            lyDo?: string | null;
        };
        "eCommerce.Catalog.Dtos.GenerateVariantsDto": {
            /** Format: double */
            defaultPrice?: number | null;
            /** Format: int32 */
            maxCombinations?: number | null;
        };
        "eCommerce.Catalog.Dtos.GenerateVariantsResultDto": {
            /** Format: int32 */
            created?: number;
            /** Format: int32 */
            existing?: number;
            /** Format: int32 */
            deactivated?: number;
            /** Format: int32 */
            reactivated?: number;
            skus?: string[] | null;
        };
        "eCommerce.Catalog.Dtos.HienThiHieuLucDto": {
            /** Format: uuid */
            productId?: string;
            trangThai?: string | null;
            coBanGhiTuongMinh?: boolean;
            lyDo?: string | null;
            dangHienThi?: boolean;
        };
        "eCommerce.Catalog.Dtos.HienThiKenhDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            productId?: string;
            channelCode?: string | null;
            tenKenh?: string | null;
            trangThai?: string | null;
            lyDo?: string | null;
            /** Format: date-time */
            creationTime?: string;
            /** Format: date-time */
            lastModificationTime?: string | null;
            kenhConHoatDong?: boolean;
        };
        "eCommerce.Catalog.Dtos.MoveCategoryDto": {
            /** Format: uuid */
            parentId?: string | null;
        };
        "eCommerce.Catalog.Dtos.ProductAttributeSelectionDto": {
            /** Format: uuid */
            attributeId?: string;
            attributeCode?: string | null;
            /** Format: uuid */
            attributeValueId?: string;
            value?: string | null;
        };
        "eCommerce.Catalog.Dtos.ProductDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            slug?: string | null;
            description?: string | null;
            /** Format: uuid */
            brandId?: string | null;
            status?: string | null;
            isPublished?: boolean;
            type?: components["schemas"]["eCommerce.ProductType"];
            /** Format: uuid */
            parentId?: string | null;
            /** Format: double */
            vatPercent?: number | null;
            vatMode?: components["schemas"]["eCommerce.VatMode"];
            /** Format: int32 */
            weightGram?: number | null;
            /** Format: int32 */
            warrantyMonths?: number | null;
            /** Format: int32 */
            storageTimeDays?: number | null;
            isHot?: boolean;
            isNew?: boolean;
            externalId?: string | null;
            units?: components["schemas"]["eCommerce.Catalog.Dtos.ProductUnitDto"][] | null;
            variants?: components["schemas"]["eCommerce.Catalog.Dtos.ProductVariantDto"][] | null;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Catalog.Dtos.ProductMediaDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            productId?: string;
            url?: string | null;
            alt?: string | null;
            /** Format: int32 */
            thuTu?: number;
            laAnhChinh?: boolean;
            /** Format: int64 */
            kichThuocByte?: number;
            dinhDang?: string | null;
            contentType?: string | null;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Catalog.Dtos.ProductUnitDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            productId?: string;
            name?: string | null;
            /** Format: double */
            conversionFactor?: number;
            barcode?: string | null;
            isBase?: boolean;
            /** Format: double */
            salePrice?: number;
            /** Format: double */
            importPrice?: number | null;
            /** Format: double */
            wholesalePrice?: number | null;
            /** Format: double */
            oldPrice?: number | null;
        };
        "eCommerce.Catalog.Dtos.ProductVariantDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            productId?: string;
            sku?: string | null;
            barcode?: string | null;
            /** Format: double */
            price?: number;
            /** Format: double */
            compareAtPrice?: number | null;
            /** Format: int32 */
            weightInGrams?: number | null;
            isActive?: boolean;
        };
        "eCommerce.Catalog.Dtos.SelectAttributeValueDto": {
            /** Format: uuid */
            attributeValueId: string;
            /** Format: int32 */
            sortOrder?: number;
        };
        "eCommerce.Catalog.Dtos.SetPrimaryCategoryDto": {
            /** Format: uuid */
            categoryId: string;
        };
        "eCommerce.Catalog.Dtos.SuaAnhInput": {
            alt?: string | null;
            /** Format: int32 */
            thuTu?: number;
        };
        "eCommerce.Catalog.Dtos.TaiAnhInput": {
            /** Format: byte */
            noiDung: string;
            alt?: string | null;
            laAnhChinh?: boolean;
        };
        "eCommerce.Catalog.Dtos.TraHieuLucInput": {
            channelCode: string;
            productIds: string[];
            chiHienThi?: boolean;
        };
        "eCommerce.Catalog.Dtos.UpdateBrandDto": {
            name: string;
            slug?: string | null;
            description?: string | null;
            logoUrl?: string | null;
            /** Format: int32 */
            sortOrder?: number;
        };
        "eCommerce.Catalog.Dtos.UpdateCategoryDto": {
            name: string;
            slug?: string | null;
            /** Format: int32 */
            sortOrder?: number;
            /** Format: int32 */
            maxVariantCombinations?: number | null;
        };
        "eCommerce.Catalog.Dtos.UpdateProductDto": {
            name: string;
            slug?: string | null;
            description?: string | null;
            /** Format: uuid */
            brandId?: string | null;
            /** Format: uuid */
            parentId?: string | null;
        };
        "eCommerce.Catalog.Dtos.UpdateVariantPriceDto": {
            /** Format: double */
            price?: number;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.CatalogAttributeUsage": 0 | 1;
        "eCommerce.Channels.Dtos.ChannelShopDto": {
            /** Format: uuid */
            id?: string;
            /** Format: date-time */
            creationTime?: string;
            /** Format: uuid */
            creatorId?: string | null;
            /** Format: date-time */
            lastModificationTime?: string | null;
            /** Format: uuid */
            lastModifierId?: string | null;
            channelCode?: string | null;
            externalShopId?: string | null;
            shopName?: string | null;
            region?: string | null;
            isActive?: boolean;
            hasRefreshToken?: boolean;
            /** Format: date-time */
            accessTokenExpiresAtUtc?: string | null;
            /** Format: date-time */
            authorizationExpiresAtUtc?: string | null;
            /** Format: date-time */
            lastSyncedAtUtc?: string | null;
            pushStatus?: string | null;
            lastError?: string | null;
        };
        "eCommerce.Channels.Dtos.ChannelSyncResultDto": {
            /** Format: uuid */
            channelShopId?: string;
            channelCode?: string | null;
            /** Format: int32 */
            ordersPulled?: number;
            /** Format: int32 */
            listingsPushed?: number;
            /** Format: int32 */
            errors?: number;
            rateLimited?: boolean;
            tokenRefreshed?: boolean;
            biChanDoChuaCoNoiNhanDon?: boolean;
            lyDoChan?: string | null;
            message?: string | null;
            /** Format: date-time */
            startedAtUtc?: string;
            /** Format: date-time */
            finishedAtUtc?: string;
        };
        "eCommerce.Channels.Dtos.ConnectChannelShopDto": {
            channelCode: string;
            externalShopId: string;
            shopName: string;
            region?: string | null;
            accessToken: string;
            refreshToken?: string | null;
            /** Format: date-time */
            accessTokenExpiresAtUtc?: string | null;
            /** Format: date-time */
            refreshTokenExpiresAtUtc?: string | null;
            /** Format: date-time */
            authorizationExpiresAtUtc?: string | null;
        };
        "eCommerce.Customers.CapNhatNhomKhachInput": {
            name: string;
            description?: string | null;
        };
        "eCommerce.Customers.CapNhatPhanKhachInput": {
            type?: components["schemas"]["eCommerce.Customers.CustomerType"];
            /** Format: uuid */
            levelId?: string | null;
            /** Format: double */
            debtLimit?: number;
            /** Format: uuid */
            saleStaffId?: string | null;
            /** Format: uuid */
            referrerId?: string | null;
            taxCode?: string | null;
            /** Format: date-time */
            birthday?: string | null;
        };
        "eCommerce.Customers.CongNoHoaDonDto": {
            /** Format: uuid */
            billId?: string;
            number?: string | null;
            /** Format: double */
            totalPayment?: number;
            /** Format: double */
            paidAmount?: number;
            /** Format: double */
            debtAmount?: number;
            /** Format: date-time */
            dueDateUtc?: string | null;
            quaHan?: boolean;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Customers.CustomerCareDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            customerId?: string;
            type?: string | null;
            content?: string | null;
            /** Format: uuid */
            staffId?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
            /** Format: date-time */
            nextFollowUpAtUtc?: string | null;
            /** Format: date-time */
            creationTime?: string;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Customers.CustomerCareType": 0 | 1 | 2 | 3 | 4;
        "eCommerce.Customers.CustomerDetailDto": {
            /** Format: uuid */
            id?: string;
            name?: string | null;
            email?: string | null;
            phone?: string | null;
            /** Format: uuid */
            identityUserId?: string | null;
            status?: string | null;
            dungDuoc?: boolean;
            laKhachVangLai?: boolean;
            /** Format: uuid */
            customerGroupId?: string | null;
            /** Format: double */
            lifetimeValueAmount?: number | null;
            lifetimeValueCurrency?: string | null;
            /** Format: date-time */
            creationTime?: string;
            type?: string | null;
            /** Format: uuid */
            levelId?: string | null;
            levelName?: string | null;
            /** Format: double */
            points?: number;
            /** Format: double */
            accumulatedAmount?: number;
            /** Format: double */
            debtLimit?: number;
            /** Format: double */
            debtBalance?: number;
            vuotHanMucNo?: boolean;
            /** Format: uuid */
            saleStaffId?: string | null;
            /** Format: uuid */
            referrerId?: string | null;
            taxCode?: string | null;
            /** Format: date-time */
            birthday?: string | null;
            /** Format: double */
            levelDiscountPercent?: number | null;
            /** Format: int32 */
            soDonHang?: number;
            /** Format: int32 */
            soHoaDonBanLe?: number;
            /** Format: double */
            tongBanLe?: number;
            /** Format: double */
            tongDaTraHang?: number;
            coNoQuaHan?: boolean;
            congNo?: components["schemas"]["eCommerce.Customers.CongNoHoaDonDto"][] | null;
        };
        "eCommerce.Customers.CustomerDto": {
            /** Format: uuid */
            id?: string;
            name?: string | null;
            email?: string | null;
            phone?: string | null;
            /** Format: uuid */
            identityUserId?: string | null;
            status?: string | null;
            dungDuoc?: boolean;
            laKhachVangLai?: boolean;
            /** Format: uuid */
            customerGroupId?: string | null;
            /** Format: double */
            lifetimeValueAmount?: number | null;
            lifetimeValueCurrency?: string | null;
            /** Format: date-time */
            creationTime?: string;
            type?: string | null;
            /** Format: uuid */
            levelId?: string | null;
            levelName?: string | null;
            /** Format: double */
            points?: number;
            /** Format: double */
            accumulatedAmount?: number;
            /** Format: double */
            debtLimit?: number;
            /** Format: double */
            debtBalance?: number;
            vuotHanMucNo?: boolean;
            /** Format: uuid */
            saleStaffId?: string | null;
            /** Format: uuid */
            referrerId?: string | null;
            taxCode?: string | null;
            /** Format: date-time */
            birthday?: string | null;
        };
        "eCommerce.Customers.CustomerGroupDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            description?: string | null;
            /** Format: int32 */
            soKhach?: number;
        };
        "eCommerce.Customers.CustomerLevelDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            /** Format: double */
            minAccumulatedAmount?: number;
            /** Format: double */
            discountPercent?: number;
            /** Format: int32 */
            sortOrder?: number;
            isActive?: boolean;
            note?: string | null;
        };
        "eCommerce.Customers.CustomerTabCountsDto": {
            /** Format: int32 */
            total?: number;
            tabs?: components["schemas"]["eCommerce.Customers.CustomerTabDto"][] | null;
        };
        "eCommerce.Customers.CustomerTabDto": {
            key?: string | null;
            label?: string | null;
            /** Format: int32 */
            count?: number;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Customers.CustomerType": 0 | 1 | 2;
        "eCommerce.Customers.DatPhamViDuLieuInput": {
            roleName: string;
            scope: components["schemas"]["eCommerce.Customers.PhamViDuLieu"];
        };
        "eCommerce.Customers.DatQuyenInput": {
            roleName: string;
            permissionName: string;
            isGranted?: boolean;
        };
        "eCommerce.Customers.DatQuyenKetQuaDto": {
            roleName?: string | null;
            permissionName?: string | null;
            isGranted?: boolean;
        };
        "eCommerce.Customers.DepartmentDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            /** Format: uuid */
            storeId?: string | null;
            /** Format: uuid */
            parentId?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Customers.DiaChiCaNhanDto": {
            /** Format: uuid */
            linkId?: string;
            /** Format: uuid */
            addressId?: string;
            addressType?: string | null;
            label?: string | null;
            isDefault?: boolean;
            daGo?: boolean;
            /** Format: date-time */
            lastUsedAtUtc?: string | null;
            diaChiDayDu?: string | null;
            trangThai?: string | null;
            coDungDuoc?: boolean;
            nguon?: string | null;
        };
        "eCommerce.Customers.DiaChiTrongSoDto": {
            /** Format: uuid */
            linkId?: string;
            /** Format: uuid */
            addressId?: string;
            addressType?: string | null;
            label?: string | null;
            isDefault?: boolean;
            /** Format: date-time */
            lastUsedAtUtc?: string | null;
            coDungDuoc?: boolean;
            diaChi?: components["schemas"]["eCommerce.Address.DiaChiSnapshotDto"];
        };
        "eCommerce.Customers.DoiChieuSoDuDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            points?: number;
            /** Format: double */
            accumulatedAmount?: number;
            /** Format: double */
            debtLimit?: number;
            /** Format: double */
            debtBalance?: number;
            /** Format: double */
            tongHoaDon?: number;
            /** Format: double */
            tongTraHang?: number;
            /** Format: double */
            tongDonHang?: number;
            /** Format: double */
            tongTraDonHang?: number;
            /** Format: double */
            tongNoHoaDon?: number;
            tienTichLuyKhop?: boolean;
            congNoKhop?: boolean;
        };
        "eCommerce.Customers.DonHangCaNhanDto": {
            /** Format: uuid */
            orderId?: string;
            soDon?: string | null;
            maKenh?: string | null;
            tienTe?: string | null;
            /** Format: double */
            tongTien?: number;
            trangThai?: string | null;
            trangThaiThanhToan?: string | null;
            /** Format: date-time */
            ngayTaoUtc?: string;
            cacDong?: components["schemas"]["eCommerce.Customers.DongHangCaNhanDto"][] | null;
        };
        "eCommerce.Customers.DongDuLieuCaNhanDto": {
            truong?: string | null;
            giaTri?: string | null;
            nguon?: string | null;
            lyDo?: string | null;
            laDuLieuCaNhan?: boolean;
        };
        "eCommerce.Customers.DongHangCaNhanDto": {
            maSku?: string | null;
            /** Format: int32 */
            soLuong?: number;
            /** Format: double */
            donGia?: number;
            nguon?: string | null;
        };
        "eCommerce.Customers.KetQuaNhatKyXuatDuLieuDto": {
            cacDong?: components["schemas"]["eCommerce.Customers.NhatKyXuatDuLieuDto"][] | null;
            /** Format: int32 */
            tongSo?: number;
            biCat?: boolean;
        };
        "eCommerce.Customers.NangCapKhachInput": {
            /** Format: uuid */
            identityUserId?: string;
        };
        "eCommerce.Customers.NhatKyXuatDuLieuDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            customerId?: string;
            tenKhach?: string | null;
            nguoiXuat?: string | null;
            /** Format: date-time */
            xuatLucUtc?: string;
            /** Format: int32 */
            soDongHoSo?: number;
            /** Format: int32 */
            soDonHang?: number;
            donHangBiCat?: boolean;
            lyDo?: string | null;
        };
        "eCommerce.Customers.PermissionDto": {
            name?: string | null;
            displayName?: string | null;
            parentName?: string | null;
            laQuyenDoc?: boolean;
        };
        "eCommerce.Customers.PermissionGroupDto": {
            name?: string | null;
            permissions?: components["schemas"]["eCommerce.Customers.PermissionDto"][] | null;
        };
        "eCommerce.Customers.PermissionMatrixDto": {
            groups?: components["schemas"]["eCommerce.Customers.PermissionGroupDto"][] | null;
            roles?: string[] | null;
            grantedByRole?: {
                [key: string]: string[];
            } | null;
        };
        "eCommerce.Customers.PhamViCuaToiDto": {
            phamVi?: string | null;
            lyDo?: string | null;
            /** Format: uuid */
            nhanVienId?: string | null;
            /** Format: uuid */
            khoCuaHangId?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Customers.PhamViDuLieu": 0 | 1 | 2;
        "eCommerce.Customers.RoleDataScopeDto": {
            /** Format: uuid */
            id?: string;
            roleName?: string | null;
            scope?: string | null;
            scopeLabel?: string | null;
        };
        "eCommerce.Customers.SoDiaChiDto": {
            /** Format: uuid */
            customerId?: string;
            cacDiaChi?: components["schemas"]["eCommerce.Customers.DiaChiTrongSoDto"][] | null;
            /** Format: int32 */
            soMacDinhGiaoHang?: number;
            /** Format: int32 */
            soMacDinhHoaDon?: number;
        };
        "eCommerce.Customers.StaffDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            /** Format: uuid */
            identityUserId?: string | null;
            /** Format: uuid */
            storeId?: string | null;
            storeName?: string | null;
            /** Format: uuid */
            departmentId?: string | null;
            departmentName?: string | null;
            roleName?: string | null;
            phamViHieuLuc?: string | null;
            phone?: string | null;
            note?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Customers.StoreDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            /** Format: uuid */
            warehouseId?: string | null;
            addressText?: string | null;
            phone?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Customers.TaoCapKhachInput": {
            code: string;
            name: string;
            /** Format: double */
            minAccumulatedAmount?: number;
            /** Format: double */
            discountPercent?: number;
            /** Format: int32 */
            sortOrder?: number;
            note?: string | null;
        };
        "eCommerce.Customers.TaoChamSocInput": {
            type: components["schemas"]["eCommerce.Customers.CustomerCareType"];
            content: string;
            /** Format: date-time */
            occurredAtUtc?: string | null;
            /** Format: uuid */
            staffId?: string | null;
            /** Format: date-time */
            nextFollowUpAtUtc?: string | null;
        };
        "eCommerce.Customers.TaoCuaHangInput": {
            code: string;
            name: string;
            /** Format: uuid */
            warehouseId?: string | null;
            addressText?: string | null;
            phone?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Customers.TaoKhachInput": {
            name?: string | null;
            email?: string | null;
            phone?: string | null;
            idempotencyKey?: string | null;
        };
        "eCommerce.Customers.TaoNhanVienInput": {
            code: string;
            name: string;
            /** Format: uuid */
            identityUserId?: string | null;
            /** Format: uuid */
            storeId?: string | null;
            /** Format: uuid */
            departmentId?: string | null;
            roleName?: string | null;
            phone?: string | null;
            note?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Customers.TaoNhomKhachInput": {
            code: string;
            name: string;
            description?: string | null;
        };
        "eCommerce.Customers.TaoPhongBanInput": {
            code: string;
            name: string;
            /** Format: uuid */
            storeId?: string | null;
            /** Format: uuid */
            parentId?: string | null;
            isActive?: boolean;
        };
        "eCommerce.Customers.ThemDiaChiInput": {
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            xaCode?: string | null;
            soNhaDuong?: string | null;
            label?: string | null;
            addressType?: string | null;
            laMacDinh?: boolean;
        };
        "eCommerce.Customers.XuatDuLieuCaNhanDto": {
            /** Format: uuid */
            customerId?: string;
            tenKhach?: string | null;
            /** Format: date-time */
            xuatLucUtc?: string;
            nguoiXuat?: string | null;
            canhBao?: string | null;
            cacDong?: components["schemas"]["eCommerce.Customers.DongDuLieuCaNhanDto"][] | null;
            donHang?: components["schemas"]["eCommerce.Customers.DonHangCaNhanDto"][] | null;
            donHangBiCat?: boolean;
            /** Format: int32 */
            tongSoDon?: number;
            soDiaChi?: components["schemas"]["eCommerce.Customers.DiaChiCaNhanDto"][] | null;
        };
        "eCommerce.EInvoice.Application.DanhDauKetQuaCqtRequest": {
            phanHoiCqt?: string | null;
        };
        "eCommerce.EInvoice.Application.EInvoiceDto": {
            /** Format: uuid */
            id?: string;
            kyHieuMauSo?: string | null;
            soHoaDon?: string | null;
            /** Format: date-time */
            ngayLap?: string;
            status?: components["schemas"]["eCommerce.EInvoice.EInvoiceStatus"];
            taxAuthorityStatus?: components["schemas"]["eCommerce.EInvoice.TaxAuthorityStatus"];
            maCQT?: string | null;
            loiCQT?: string | null;
        };
        "eCommerce.EInvoice.Application.KetQuaGuiCqtGd0Result": {
            /** Format: uuid */
            hoaDonId?: string;
            soHoaDon?: string | null;
            trangThai?: components["schemas"]["eCommerce.EInvoice.EInvoiceStatus"];
            trangThaiCqt?: components["schemas"]["eCommerce.EInvoice.TaxAuthorityStatus"];
            maCQT?: string | null;
            loiCQT?: string | null;
            thanhCong?: boolean;
        };
        "eCommerce.EInvoice.Application.KyHoaDonRequest": {
            xmlDaKy?: string | null;
        };
        "eCommerce.EInvoice.Application.KyHoanTatGd0Request": {
            hashDaKy?: string | null;
            /** Format: uuid */
            chungThuSoId?: string;
            chuKy?: string | null;
            nguoiKy?: string | null;
            xmlDaKy?: string | null;
            /** Format: date-time */
            thoiDiemKy?: string;
        };
        "eCommerce.EInvoice.Application.PhatHanhHoaDonGd0Request": {
            /** Format: int32 */
            schemaVersion?: number;
            tinhCode?: string | null;
            xaCode?: string | null;
            kyHieuMauSo?: string | null;
            /** Format: date-time */
            ngayLap?: string;
        };
        "eCommerce.EInvoice.Application.PhatHanhHoaDonGd0Result": {
            /** Format: uuid */
            hoaDonId?: string;
            soHoaDon?: string | null;
            kyHieuMauSo?: string | null;
            trangThai?: components["schemas"]["eCommerce.EInvoice.EInvoiceStatus"];
            diaChiDaXacMinh?: string | null;
            hashTaiLieu?: string | null;
            /** Format: uuid */
            yeuCauKyId?: string;
            trangThaiKy?: components["schemas"]["eCommerce.Signing.SigningRequestStatus"];
        };
        "eCommerce.EInvoice.Application.TaoHoaDonRequest": {
            kyHieuMauSo?: string | null;
            /** Format: date-time */
            ngayLap?: string;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.EInvoice.EInvoiceStatus": 0 | 1 | 2 | 3 | 4 | 5;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.EInvoice.TaxAuthorityStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.FulfillmentStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 | 17;
        "eCommerce.HttpApi.Controllers.CancelOrderBody": {
            cancelledBy?: components["schemas"]["eCommerce.FulfillmentStatus"];
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            businessReason?: components["schemas"]["eCommerce.OrderReasonCode"];
            reasonText?: string | null;
        };
        "eCommerce.HttpApi.Controllers.CancelShipmentRequest": {
            reason: string;
        };
        "eCommerce.HttpApi.Controllers.ChangeOrderStatusBody": {
            toStatus?: components["schemas"]["eCommerce.FulfillmentStatus"];
            /** Format: int64 */
            expectedVersion?: number;
            reasonCode?: string | null;
            reasonText?: string | null;
        };
        "eCommerce.HttpApi.Controllers.OverrideShipmentStatusRequest": {
            targetStatus: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            reason: string;
        };
        "eCommerce.HttpApi.Controllers.ResolveDiscrepancyRequest": {
            resolutionNote: string;
        };
        "eCommerce.HttpApi.Controllers.SystemController+MeResult": {
            /** Format: uuid */
            userId?: string | null;
            userName?: string | null;
            /** Format: uuid */
            tenantId?: string | null;
            permissions?: string[] | null;
            /** Format: int32 */
            permissionCount?: number;
        };
        "eCommerce.HttpApi.Controllers.SystemController+PermissionsResult": {
            granted?: string[] | null;
            /** Format: int32 */
            count?: number;
        };
        "eCommerce.HttpApi.Controllers.SystemController+PingResult": {
            service?: string | null;
            apiVersion?: string | null;
            /** Format: date-time */
            serverTimeUtc?: string;
            authenticated?: boolean;
        };
        "eCommerce.HttpApi.Controllers.VoucherOverrideLimitInput": {
            /** Format: int32 */
            newMaxUsage?: number;
            reason?: string | null;
        };
        "eCommerce.HttpApi.Controllers.VoucherReasonInput": {
            reason?: string | null;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressMappingDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Address.AddressMappingDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.AddressReviewDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Address.AddressReviewDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Address.UnitMappingImportDto, eCommerce.Address.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Address.UnitMappingImportDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockBalanceDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Inventory.StockBalanceDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Inventory.StockDocumentDto, eCommerce.Inventory.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Inventory.StockDocumentDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Application.Contracts.Pos.CashSessionDto, eCommerce.Pos.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Application.Contracts.Pos.CashSessionDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.HttpApi.Dtos.ProductListItemDto, eCommerce.HttpApi, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.HttpApi.Dtos.ProductListItemDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyAdjustmentRequestDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Loyalty.LoyaltyLedgerEntryDto, eCommerce.Loyalty.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Loyalty.LoyaltyLedgerEntryDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationQueueItemDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Notification.NotificationQueueItemDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Notification.NotificationTemplateDto, eCommerce.Notification.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Notification.NotificationTemplateDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.PromotionListItemDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionListItemDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.RedemptionDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Promotions.Contracts.RedemptionDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ApiPage`1[[eCommerce.Promotions.Contracts.VoucherDto, eCommerce.Promotions.Application.Contracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]": {
            items?: components["schemas"]["eCommerce.Promotions.Contracts.VoucherDto"][] | null;
            /** Format: int64 */
            total?: number;
            /** Format: int32 */
            page?: number;
            /** Format: int32 */
            pageSize?: number;
        };
        "eCommerce.HttpApi.Dtos.ProductDetailDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            slug?: string | null;
            status?: string | null;
            isPublished?: boolean;
            sku?: string | null;
            barcode?: string | null;
            /** Format: double */
            price?: number | null;
            /** Format: double */
            compareAtPrice?: number | null;
            /** Format: int32 */
            weightInGrams?: number | null;
            /** Format: int32 */
            variantCount?: number;
            type?: string | null;
            /** Format: double */
            vatPercent?: number | null;
            vatMode?: string | null;
            /** Format: int32 */
            unitCount?: number;
            /** Format: date-time */
            creationTime?: string;
            description?: string | null;
            /** Format: uuid */
            brandId?: string | null;
            /** Format: uuid */
            parentId?: string | null;
            /** Format: int32 */
            weightGram?: number | null;
            /** Format: int32 */
            warrantyMonths?: number | null;
            /** Format: int32 */
            storageTimeDays?: number | null;
            isHot?: boolean;
            isNew?: boolean;
            externalId?: string | null;
            units?: components["schemas"]["eCommerce.HttpApi.Dtos.ProductUnitApiDto"][] | null;
            variants?: components["schemas"]["eCommerce.HttpApi.Dtos.ProductVariantApiDto"][] | null;
        };
        "eCommerce.HttpApi.Dtos.ProductListItemDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            slug?: string | null;
            status?: string | null;
            isPublished?: boolean;
            sku?: string | null;
            barcode?: string | null;
            /** Format: double */
            price?: number | null;
            /** Format: double */
            compareAtPrice?: number | null;
            /** Format: int32 */
            weightInGrams?: number | null;
            /** Format: int32 */
            variantCount?: number;
            type?: string | null;
            /** Format: double */
            vatPercent?: number | null;
            vatMode?: string | null;
            /** Format: int32 */
            unitCount?: number;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.HttpApi.Dtos.ProductLookupResultDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            sku?: string | null;
            barcode?: string | null;
            /** Format: double */
            price?: number | null;
            status?: string | null;
        };
        "eCommerce.HttpApi.Dtos.ProductUnitApiDto": {
            /** Format: uuid */
            id?: string;
            name?: string | null;
            /** Format: double */
            conversionFactor?: number;
            barcode?: string | null;
            isBase?: boolean;
            /** Format: double */
            salePrice?: number;
            /** Format: double */
            importPrice?: number | null;
            /** Format: double */
            wholesalePrice?: number | null;
            /** Format: double */
            oldPrice?: number | null;
        };
        "eCommerce.HttpApi.Dtos.ProductVariantApiDto": {
            /** Format: uuid */
            id?: string;
            sku?: string | null;
            barcode?: string | null;
            /** Format: double */
            price?: number;
            /** Format: double */
            compareAtPrice?: number | null;
            /** Format: int32 */
            weightInGrams?: number | null;
            isActive?: boolean;
        };
        "eCommerce.Inventory.DonDepDoiSoatInput": {
            /** Format: int32 */
            soNgay?: number | null;
            chiXemTruoc?: boolean;
        };
        "eCommerce.Inventory.DongLechDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            reconRunId?: string;
            /** Format: uuid */
            warehouseId?: string;
            warehouseCode?: string | null;
            sku?: string | null;
            /** Format: double */
            onHand?: number;
            /** Format: double */
            tongSoCai?: number;
            /** Format: double */
            chenhLech?: number;
            vuotNguong?: boolean;
            daXuLy?: boolean;
            /** Format: date-time */
            xuLyLucUtc?: string | null;
            nguoiXuLy?: string | null;
            lyDoXuLy?: string | null;
        };
        "eCommerce.Inventory.Dtos.DatNganSachInput": {
            /** Format: uuid */
            warehouseId?: string;
            sku: string;
            channelCode: string;
            /** Format: int32 */
            soLuong?: number;
            idempotencyKey?: string | null;
            referenceType?: string | null;
            referenceId?: string | null;
        };
        "eCommerce.Inventory.Dtos.LyDoNganSachInput": {
            lyDo: string;
        };
        "eCommerce.Inventory.Dtos.StockAllotmentDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            warehouseId?: string;
            sku?: string | null;
            channelCode?: string | null;
            /** Format: int32 */
            allottedQuantity?: number;
            /** Format: int32 */
            reservedQuantity?: number;
            /** Format: int32 */
            availableToPromise?: number;
            /** Format: int32 */
            priority?: number;
            status?: string | null;
            /** Format: date-time */
            frozenAtUtc?: string | null;
            releaseReason?: string | null;
        };
        "eCommerce.Inventory.KetQuaDonDepDoiSoatDto": {
            /** Format: int32 */
            soNgay?: number;
            /** Format: date-time */
            mocUtc?: string;
            chiXemTruoc?: boolean;
            /** Format: int32 */
            soDongDuDieuKien?: number;
            /** Format: int32 */
            soDongDaXoa?: number;
            /** Format: int32 */
            soDongGiuLaiChuaXuLy?: number;
            /** Format: int32 */
            soDongGiuLaiChoXacNhan?: number;
        };
        "eCommerce.Inventory.LuotDoiSoatDto": {
            /** Format: uuid */
            id?: string;
            /** Format: date-time */
            batDauUtc?: string;
            /** Format: date-time */
            ketThucUtc?: string;
            /** Format: double */
            soGiayQuet?: number;
            /** Format: int32 */
            soCapDaDo?: number;
            /** Format: int32 */
            soLech?: number;
            /** Format: int32 */
            soLechVuotNguong?: number;
            coVuotNguong?: boolean;
            donViNguong?: string | null;
            /** Format: double */
            giaTriNguong?: number;
            hanhDong?: string | null;
            nguongHopLe?: boolean;
            ketLuan?: string | null;
            /** Format: int32 */
            soLechChuaXuLy?: number;
            choXacNhan?: boolean;
            daXacNhan?: boolean;
            /** Format: uuid */
            confirmedByUserId?: string | null;
            confirmedByName?: string | null;
            /** Format: date-time */
            confirmedAtUtc?: string | null;
            confirmNote?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Inventory.ReservationStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Inventory.StockCounterpartyType": 1 | 2 | 3 | 4 | 20 | 21;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Inventory.StockDocumentDirection": 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Inventory.StockDocumentMode": 1 | 2 | 3 | 4 | 5 | 6 | 8 | 10 | 13 | 14 | 15 | 16 | 17 | 18 | 19;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Inventory.StockDocumentStatus": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Inventory.StockDocumentType": 0 | 1 | 2 | 3 | 4;
        "eCommerce.Inventory.XacNhanLuotInput": {
            ghiChu?: string | null;
        };
        "eCommerce.Inventory.XuLyLechInput": {
            nguoiXuLy?: string | null;
            lyDo?: string | null;
        };
        "eCommerce.Loyalty.AdjustPointsDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            amount?: number;
            reason?: string | null;
            ticketId?: string | null;
        };
        "eCommerce.Loyalty.LoyaltyAdjustmentRequestDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            accountId?: string;
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            amount?: number;
            reason?: string | null;
            ticketId?: string | null;
            status?: string | null;
            /** Format: uuid */
            requestedBy?: string;
            /** Format: uuid */
            decidedBy?: string | null;
            /** Format: date-time */
            createdAtUtc?: string;
            /** Format: date-time */
            decidedAtUtc?: string | null;
            /** Format: date-time */
            appliedAtUtc?: string | null;
        };
        "eCommerce.Loyalty.LoyaltyBalanceDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            balance?: number;
            hasAccount?: boolean;
            status?: string | null;
            /** Format: double */
            expiringSoon?: number;
            /** Format: int32 */
            expiringSoonWindowDays?: number;
        };
        "eCommerce.Loyalty.LoyaltyLedgerEntryDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            accountId?: string;
            /** Format: uuid */
            customerId?: string;
            entryType?: string | null;
            /** Format: double */
            amountDelta?: number;
            /** Format: double */
            balanceAfter?: number;
            referenceType?: string | null;
            referenceId?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
            note?: string | null;
        };
        "eCommerce.Loyalty.LoyaltyReconciliationDto": {
            /** Format: uuid */
            customerId?: string | null;
            /** Format: double */
            pointsFromDirectory?: number;
            /** Format: double */
            pointsFromLots?: number;
            /** Format: double */
            difference?: number;
            /** Format: int32 */
            customersChecked?: number;
            truncated?: boolean;
            items?: components["schemas"]["eCommerce.Loyalty.LoyaltyReconciliationItemDto"][] | null;
        };
        "eCommerce.Loyalty.LoyaltyReconciliationItemDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            pointsFromDirectory?: number;
            /** Format: double */
            pointsFromLots?: number;
            /** Format: double */
            difference?: number;
        };
        "eCommerce.Loyalty.LoyaltyRedemptionDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            accountId?: string;
            /** Format: uuid */
            customerId?: string;
            /** Format: uuid */
            orderId?: string | null;
            /** Format: uuid */
            retailBillId?: string | null;
            /** Format: double */
            amount?: number;
            status?: string | null;
            idempotencyKey?: string | null;
            /** Format: date-time */
            appliedAtUtc?: string;
            /** Format: date-time */
            voidedAtUtc?: string | null;
            voidReason?: string | null;
            /** Format: double */
            balanceAfter?: number;
        };
        "eCommerce.Loyalty.PreviewRedeemDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            orderAmount?: number;
            currency: string;
        };
        "eCommerce.Loyalty.RedeemPointsDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: uuid */
            orderId?: string;
            /** Format: double */
            amount?: number;
            currency: string;
        };
        "eCommerce.Loyalty.RedeemPreviewDto": {
            /** Format: uuid */
            customerId?: string;
            /** Format: double */
            maxRedeemable?: number;
            /** Format: double */
            balance?: number;
            /** Format: double */
            minRedeemAmount?: number;
            /** Format: int32 */
            maxRedeemPercentOfOrder?: number;
        };
        "eCommerce.Loyalty.RejectAdjustmentDto": {
            reason?: string | null;
        };
        "eCommerce.Loyalty.VoidRedeemDto": {
            reason?: string | null;
        };
        "eCommerce.Messaging.ChiTietDlqDto": {
            /** Format: uuid */
            id?: string;
            tenSuKien?: string | null;
            khoaNghiepVu?: string | null;
            lyDo?: string | null;
            moTaLyDo?: string | null;
            loi?: string | null;
            /** Format: date-time */
            vaoDlqLucUtc?: string;
            correlationId?: string | null;
            daXuLy?: boolean;
            /** Format: date-time */
            xuLyLucUtc?: string | null;
            nguoiXuLy?: string | null;
            lyDoXuLy?: string | null;
            payloadHash?: string | null;
            payloadJson?: string | null;
        };
        "eCommerce.Messaging.DanhDauXuLyDlqInput": {
            lyDoXuLy: string;
        };
        "eCommerce.Messaging.DlqDto": {
            /** Format: uuid */
            id?: string;
            tenSuKien?: string | null;
            khoaNghiepVu?: string | null;
            lyDo?: string | null;
            moTaLyDo?: string | null;
            loi?: string | null;
            /** Format: date-time */
            vaoDlqLucUtc?: string;
            correlationId?: string | null;
            daXuLy?: boolean;
            /** Format: date-time */
            xuLyLucUtc?: string | null;
            nguoiXuLy?: string | null;
            lyDoXuLy?: string | null;
            payloadHash?: string | null;
        };
        "eCommerce.Messaging.PhatLaiDlqKetQuaDto": {
            /** Format: uuid */
            id?: string;
            tenSuKien?: string | null;
            daPhatLai?: boolean;
            lyDo?: string | null;
            /** Format: date-time */
            phatLaiLucUtc?: string | null;
            /** Format: int32 */
            soLanPhatLai?: number;
            daXuLy?: boolean;
        };
        "eCommerce.Messaging.ThongKeDlqDto": {
            /** Format: int32 */
            soChuaXuLy?: number;
            /** Format: int32 */
            soDaXuLy?: number;
            /** Format: date-time */
            cuNhatChuaXuLyUtc?: string | null;
            theoLyDo?: {
                [key: string]: number;
            } | null;
        };
        "eCommerce.Notification.CancelQueueItemRequest": {
            lyDo?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.ChannelKind": 0 | 1 | 2;
        "eCommerce.Notification.CreateBatchDto": {
            code?: string | null;
            /** Format: uuid */
            templateId?: string;
            /** Format: uuid */
            templateVersionId?: string;
            idempotencyKey?: string | null;
            /** Format: int32 */
            totalItems?: number;
            correlationId?: string | null;
        };
        "eCommerce.Notification.CreateTemplateDto": {
            code?: string | null;
            name?: string | null;
            channelKind?: components["schemas"]["eCommerce.Notification.ChannelKind"];
            locale?: string | null;
            purpose?: components["schemas"]["eCommerce.Notification.NotificationPurpose"];
            bodyFormat?: components["schemas"]["eCommerce.Notification.NotificationBodyFormat"];
        };
        "eCommerce.Notification.EnqueueResult": {
            /** Format: uuid */
            queueItemId?: string;
            alreadyQueued?: boolean;
            status?: string | null;
            errorCode?: string | null;
        };
        "eCommerce.Notification.NotificationBatchDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            /** Format: uuid */
            templateId?: string;
            /** Format: uuid */
            templateVersionId?: string;
            status?: components["schemas"]["eCommerce.Notification.NotificationBatchStatus"];
            /** Format: int32 */
            totalItems?: number;
            /** Format: uuid */
            createdByUserId?: string | null;
            /** Format: uuid */
            approvedByUserId?: string | null;
            /** Format: date-time */
            approvedAtUtc?: string | null;
            correlationId?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationBatchStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationBodyFormat": 0 | 1;
        "eCommerce.Notification.NotificationPlaceholderDto": {
            name?: string | null;
            kind?: components["schemas"]["eCommerce.Notification.NotificationPlaceholderKind"];
            required?: boolean;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationPlaceholderKind": 0 | 1 | 2 | 3 | 4;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationPurpose": 0 | 1 | 2;
        "eCommerce.Notification.NotificationQueueEventDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            queueItemId?: string;
            eventType?: components["schemas"]["eCommerce.Notification.NotificationQueueEventType"];
            fromStatus?: components["schemas"]["eCommerce.Notification.NotificationQueueStatus"];
            toStatus?: components["schemas"]["eCommerce.Notification.NotificationQueueStatus"];
            reasonMasked?: string | null;
            errorCode?: string | null;
            correlationId?: string | null;
            /** Format: uuid */
            actorUserId?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationQueueEventType": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12;
        "eCommerce.Notification.NotificationQueueItemDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            tenantId?: string | null;
            idempotencyKey?: string | null;
            /** Format: uuid */
            rootItemId?: string | null;
            /** Format: uuid */
            batchId?: string | null;
            sourceEventType?: string | null;
            sourceAggregateId?: string | null;
            channelKind?: components["schemas"]["eCommerce.Notification.ChannelKind"];
            /** Format: uuid */
            templateId?: string;
            /** Format: uuid */
            templateVersionId?: string;
            recipientMasked?: string | null;
            renderedSubject?: string | null;
            renderedBodyMasked?: string | null;
            /** Format: int32 */
            priority?: number;
            status?: components["schemas"]["eCommerce.Notification.NotificationQueueStatus"];
            /** Format: int32 */
            attemptCount?: number;
            /** Format: date-time */
            scheduledAtUtc?: string;
            /** Format: date-time */
            expiresAtUtc?: string | null;
            /** Format: date-time */
            dispatchedAtUtc?: string | null;
            lastErrorCode?: string | null;
            lastReasonMasked?: string | null;
            correlationId?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationQueueStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7;
        "eCommerce.Notification.NotificationTemplateDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            tenantId?: string | null;
            code?: string | null;
            name?: string | null;
            channelKind?: components["schemas"]["eCommerce.Notification.ChannelKind"];
            locale?: string | null;
            purpose?: components["schemas"]["eCommerce.Notification.NotificationPurpose"];
            /** Format: int32 */
            coalesceWindowSeconds?: number;
            /** Format: int32 */
            defaultExpiresAfterSeconds?: number | null;
            status?: components["schemas"]["eCommerce.Notification.NotificationTemplateStatus"];
            /** Format: uuid */
            currentPublishedVersionId?: string | null;
            isSystem?: boolean;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Notification.NotificationTemplateStatus": 0 | 1 | 2;
        "eCommerce.Notification.NotificationTemplateVersionDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            templateId?: string;
            /** Format: int32 */
            version?: number;
            subject?: string | null;
            bodyText?: string | null;
            bodyFormat?: components["schemas"]["eCommerce.Notification.NotificationBodyFormat"];
            placeholders?: components["schemas"]["eCommerce.Notification.NotificationPlaceholderDto"][] | null;
            contentHash?: string | null;
            /** Format: date-time */
            publishedAtUtc?: string;
            /** Format: uuid */
            publishedByUserId?: string | null;
        };
        "eCommerce.Notification.PreviewResultDto": {
            subject?: string | null;
            body?: string | null;
            bodyFingerprint?: string | null;
        };
        "eCommerce.Notification.PreviewTemplateDto": {
            /** Format: uuid */
            templateId?: string;
            /** Format: uuid */
            templateVersionId?: string | null;
            sampleData?: {
                [key: string]: string;
            } | null;
        };
        "eCommerce.Notification.PublishTemplateVersionDto": {
            /** Format: uuid */
            templateId?: string;
            subject?: string | null;
            bodyText?: string | null;
            placeholders?: components["schemas"]["eCommerce.Notification.NotificationPlaceholderDto"][] | null;
            bodyFormat?: components["schemas"]["eCommerce.Notification.NotificationBodyFormat"];
        };
        "eCommerce.Notification.SendManualRequest": {
            idempotencyKey?: string | null;
            templateCode?: string | null;
            channelKind?: components["schemas"]["eCommerce.Notification.ChannelKind"];
            locale?: string | null;
            recipient?: string | null;
            data?: {
                [key: string]: string;
            } | null;
            /** Format: int32 */
            priority?: number;
            /** Format: date-time */
            scheduledAtUtc?: string;
            /** Format: date-time */
            expiresAtUtc?: string | null;
            /** Format: uuid */
            batchId?: string | null;
            sourceAggregateId?: string | null;
            correlationId?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.OrderReasonCode": 1 | 2 | 3 | 4 | 5 | 6 | 8 | 9 | 10 | 11 | 12 | 14 | 16 | 18 | 19 | 20 | 22 | 23 | 24 | 25 | 26 | 29 | 30 | 35;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.OrderSource": 1 | 2 | 10 | 20 | 21 | 41 | 42 | 43 | 45 | 48 | 49 | 50 | 51 | 52;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.OrderStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.OrderType": 1 | 2 | 3 | 5 | 10 | 12 | 14 | 15 | 16 | 17;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentDiscrepancyKind": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentDiscrepancySeverity": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentDiscrepancyStatus": 0 | 1 | 2 | 3;
        "eCommerce.PaymentHub.HoanTienInput": {
            /** Format: double */
            soTien?: number;
            lyDo?: string | null;
            nguoiThucHien?: string | null;
        };
        "eCommerce.PaymentHub.HoanTienKetQuaDto": {
            /** Format: uuid */
            paymentTransactionId?: string;
            merchantReference?: string | null;
            daNhanYeuCau?: boolean;
            daHoanThat?: boolean;
            choXacNhan?: boolean;
            /** Format: double */
            conHoanDuoc?: number;
            /** Format: double */
            daHoanTong?: number;
            maPhanHoi?: string | null;
            thongDiep?: string | null;
            maGiaoDichHoan?: string | null;
            lyDoThatBai?: string | null;
            loiHaTang?: string | null;
            trangThaiSau?: string | null;
            /** Format: uuid */
            paymentRefundId?: string;
            maYeuCauHoan?: string | null;
            trangThaiDongHoan?: string | null;
        };
        "eCommerce.PaymentHub.KetQuaDoiSoatThanhToanDto": {
            /** Format: int32 */
            soDaXet?: number;
            /** Format: int32 */
            soDoiTrangThai?: number;
            /** Format: int32 */
            soKhongXacDinh?: number;
            /** Format: int32 */
            soThuDuoc?: number;
            /** Format: int32 */
            soLoi?: number;
            maDaDoi?: string[] | null;
        };
        "eCommerce.PaymentHub.PaymentTransactionDto": {
            /** Format: uuid */
            id?: string;
            providerCode?: string | null;
            /** Format: uuid */
            orderId?: string | null;
            merchantReference?: string | null;
            providerTransactionId?: string | null;
            /** Format: double */
            amount?: number;
            /** Format: double */
            refundedAmount?: number;
            /** Format: double */
            conHoanDuoc?: number;
            currency?: string | null;
            status?: string | null;
            /** Format: date-time */
            paidAtUtc?: string | null;
            failureReason?: string | null;
            /** Format: int32 */
            webhookReceivedCount?: number;
            /** Format: date-time */
            creationTime?: string;
            daThuTien?: boolean;
        };
        "eCommerce.PaymentHub.TaoGiaoDichInput": {
            /** Format: uuid */
            orderId?: string | null;
            soDon?: string | null;
            /** Format: double */
            soTien?: number;
            tienTe?: string | null;
            returnUrl?: string | null;
            ipnUrl?: string | null;
            clientIp?: string | null;
            noiDung?: string | null;
        };
        "eCommerce.PaymentHub.TaoGiaoDichKetQuaDto": {
            /** Format: uuid */
            paymentTransactionId?: string;
            merchantReference?: string | null;
            providerCode?: string | null;
            /** Format: double */
            amount?: number;
            currency?: string | null;
            trangThai?: string | null;
            checkoutUrl?: string | null;
            laGiaoDichDaCo?: boolean;
            loiTaoUrl?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentReconciliationLineStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentReconciliationRunStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentReconciliationTrigger": 0 | 1;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.PaymentStatus": 0 | 1 | 2 | 3 | 4 | 5;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Pos.RetailBillStatus": 0 | 1;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Pos.RetailPaymentMethod": 1 | 2 | 3 | 4 | 5 | 20;
        "eCommerce.Pricing.Dtos.AddPriceListItemDto": {
            sku: string;
            /** Format: double */
            amount?: number;
        };
        "eCommerce.Pricing.Dtos.AddTierPriceDto": {
            sku: string;
            /** Format: int32 */
            minQuantity?: number;
            /** Format: double */
            amount?: number;
        };
        "eCommerce.Pricing.Dtos.ChiTietDongDto": {
            sku?: string | null;
            /** Format: int32 */
            quantity?: number;
            baseLevel?: string | null;
            baseSource?: string | null;
            /** Format: double */
            unitPriceBeforeRounding?: number;
            winningLevel?: string | null;
            winningSource?: string | null;
            tierApplied?: boolean;
            /** Format: double */
            unitPrice?: number;
            /** Format: double */
            lineSubtotal?: number;
            /** Format: double */
            allocatedDiscount?: number;
            /** Format: double */
            allocatedFee?: number;
            /** Format: double */
            tax?: number;
            /** Format: double */
            lineTotal?: number;
            allCandidates?: components["schemas"]["eCommerce.Pricing.Dtos.ResolvedPriceCandidateDto"][] | null;
        };
        "eCommerce.Pricing.Dtos.CostEngineRunDto": {
            /** Format: uuid */
            id?: string;
            runKey?: string | null;
            /** Format: date */
            fromDate?: string;
            /** Format: date */
            toDate?: string;
            trigger?: string | null;
            trangThai?: string | null;
            /** Format: int32 */
            attempt?: number;
            /** Format: date-time */
            startedAtUtc?: string;
            /** Format: date-time */
            finishedAtUtc?: string | null;
            /** Format: int32 */
            rowsUpserted?: number;
            /** Format: int32 */
            rowsSkippedApproved?: number;
            /** Format: int32 */
            rowsFlaggedMissing?: number;
            errorMessage?: string | null;
        };
        "eCommerce.Pricing.Dtos.CostPriceDto": {
            /** Format: uuid */
            id?: string;
            sku?: string | null;
            /** Format: double */
            amount?: number;
            currencyCode?: string | null;
            /** Format: date */
            effectiveFrom?: string;
            /** Format: date */
            effectiveTo?: string | null;
            /** Format: uuid */
            approvedBy?: string | null;
            /** Format: date-time */
            approvedAtUtc?: string | null;
            daDuyet?: boolean;
        };
        "eCommerce.Pricing.Dtos.CreateCostPriceDto": {
            sku: string;
            /** Format: double */
            amountValue?: number;
            currencyCode: string;
            /** Format: date */
            effectiveFrom?: string;
            /** Format: date */
            effectiveTo?: string | null;
            idempotencyKey: string;
        };
        "eCommerce.Pricing.Dtos.CreatePriceListDto": {
            code: string;
            name: string;
            scope?: components["schemas"]["eCommerce.Pricing.PriceListScope"];
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            currencyCode?: string | null;
            /** Format: date-time */
            effectiveFrom?: string;
            /** Format: date-time */
            effectiveTo?: string | null;
            /** Format: int32 */
            priority?: number;
        };
        "eCommerce.Pricing.Dtos.CreateTierPriceSetDto": {
            code: string;
            name: string;
            scope?: components["schemas"]["eCommerce.Pricing.PriceListScope"];
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            currencyCode?: string | null;
            /** Format: date-time */
            effectiveFrom?: string;
            /** Format: date-time */
            effectiveTo?: string | null;
            /** Format: int32 */
            priority?: number;
        };
        "eCommerce.Pricing.Dtos.DongGioInput": {
            sku: string;
            /** Format: int32 */
            quantity?: number;
            /** Format: double */
            taxRate?: number;
            /** Format: double */
            listPrice?: number | null;
            listPriceCurrency?: string | null;
        };
        "eCommerce.Pricing.Dtos.GioTinhTienDto": {
            currencyCode?: string | null;
            roundingPolicyCode?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: double */
            totalDiscount?: number;
            /** Format: double */
            totalFee?: number;
            /** Format: double */
            totalTax?: number;
            /** Format: double */
            total?: number;
            lines?: components["schemas"]["eCommerce.Pricing.Dtos.ChiTietDongDto"][] | null;
        };
        "eCommerce.Pricing.Dtos.PriceCalculationRecordDto": {
            /** Format: uuid */
            id?: string;
            idempotencyKey?: string | null;
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            /** Format: date-time */
            calculatedAt?: string;
            roundingPolicyCode?: string | null;
            currencyCode?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: double */
            totalDiscount?: number;
            /** Format: double */
            totalFee?: number;
            /** Format: double */
            totalTax?: number;
            /** Format: double */
            total?: number;
            /** Format: date-time */
            creationTime?: string;
        };
        "eCommerce.Pricing.Dtos.PriceListDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            scope?: string | null;
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            currencyCode?: string | null;
            /** Format: date-time */
            effectiveFrom?: string;
            /** Format: date-time */
            effectiveTo?: string | null;
            /** Format: int32 */
            priority?: number;
            status?: string | null;
            /** Format: int32 */
            itemCount?: number;
        };
        "eCommerce.Pricing.Dtos.PriceListItemDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            priceListId?: string;
            sku?: string | null;
            /** Format: double */
            amount?: number;
            currencyCode?: string | null;
        };
        "eCommerce.Pricing.Dtos.ResolveManyInput": {
            items: components["schemas"]["eCommerce.Pricing.Dtos.ResolvePriceInput"][];
        };
        "eCommerce.Pricing.Dtos.ResolvePriceInput": {
            sku: string;
            channelCode: string;
            /** Format: uuid */
            channelShopId?: string | null;
            /** Format: int32 */
            quantity?: number;
            /** Format: date-time */
            at?: string | null;
            /** Format: double */
            listPrice?: number | null;
            listPriceCurrency?: string | null;
        };
        "eCommerce.Pricing.Dtos.ResolvedPriceCandidateDto": {
            level?: string | null;
            /** Format: double */
            amount?: number;
            /** Format: int32 */
            priority?: number;
            source?: string | null;
        };
        "eCommerce.Pricing.Dtos.ResolvedPriceDto": {
            sku?: string | null;
            channelCode?: string | null;
            /** Format: double */
            amount?: number;
            currencyCode?: string | null;
            winningLevel?: string | null;
            source?: string | null;
            allCandidates?: components["schemas"]["eCommerce.Pricing.Dtos.ResolvedPriceCandidateDto"][] | null;
        };
        "eCommerce.Pricing.Dtos.TierPriceDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            tierPriceSetId?: string;
            sku?: string | null;
            /** Format: int32 */
            minQuantity?: number;
            /** Format: double */
            amount?: number;
            currencyCode?: string | null;
        };
        "eCommerce.Pricing.Dtos.TierPriceSetDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            scope?: string | null;
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            currencyCode?: string | null;
            /** Format: date-time */
            effectiveFrom?: string;
            /** Format: date-time */
            effectiveTo?: string | null;
            /** Format: int32 */
            priority?: number;
            status?: string | null;
            /** Format: int32 */
            tierCount?: number;
        };
        "eCommerce.Pricing.Dtos.TinhGioInput": {
            items: components["schemas"]["eCommerce.Pricing.Dtos.DongGioInput"][];
            channelCode: string;
            /** Format: uuid */
            channelShopId?: string | null;
            /** Format: double */
            orderDiscount?: number;
            /** Format: double */
            orderFee?: number;
            /** Format: date-time */
            at?: string | null;
            idempotencyKey: string;
            khongGhiSoGiaiTrinh?: boolean;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Pricing.PriceListScope": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ProductStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ProductType": 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10;
        "eCommerce.Promotions.Contracts.CreatePromotionDto": {
            code?: string | null;
            name?: string | null;
            kind?: components["schemas"]["eCommerce.Promotions.PromotionKind"];
            isCumulative?: boolean;
            /** Format: int32 */
            priority?: number;
            channelScope?: string | null;
            /** Format: date-time */
            startsAtUtc?: string;
            /** Format: date-time */
            endsAtUtc?: string | null;
            discountKind?: components["schemas"]["eCommerce.Promotions.PromotionDiscountKind"];
            /** Format: double */
            discountValue?: number;
            /** Format: double */
            maxDiscountAmount?: number | null;
            /** Format: double */
            minOrderAmount?: number | null;
            currency?: string | null;
            /** Format: int32 */
            maxUsageTotal?: number | null;
            /** Format: int32 */
            maxUsagePerCustomer?: number | null;
        };
        "eCommerce.Promotions.Contracts.GenerateVouchersDto": {
            /** Format: uuid */
            promotionId?: string;
            prefix?: string | null;
            /** Format: int32 */
            length?: number;
            /** Format: int32 */
            quantity?: number;
            /** Format: int32 */
            maxUsage?: number;
        };
        "eCommerce.Promotions.Contracts.GeneratedVouchersDto": {
            /** Format: uuid */
            promotionId?: string;
            codes?: string[] | null;
            /** Format: int32 */
            count?: number;
        };
        "eCommerce.Promotions.Contracts.ImportResultDto": {
            /** Format: int32 */
            capNhat?: number;
            /** Format: int32 */
            boQua?: number;
            alreadyImported?: boolean;
        };
        "eCommerce.Promotions.Contracts.ImportRuleCostsInput": {
            fileContent?: string | null;
        };
        "eCommerce.Promotions.Contracts.PromotionBreakdownItem": {
            /** Format: uuid */
            promotionId?: string;
            /** Format: uuid */
            nodeId?: string | null;
            satisfied?: boolean;
            rejectionReason?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionRejectionReason"];
            source?: string | null;
        };
        "eCommerce.Promotions.Contracts.PromotionCartLine": {
            sku?: string | null;
            /** Format: double */
            quantity?: number;
            /** Format: double */
            unitPrice?: number;
            productGroup?: string | null;
        };
        "eCommerce.Promotions.Contracts.PromotionDetailDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            kind?: components["schemas"]["eCommerce.Promotions.PromotionKind"];
            status?: components["schemas"]["eCommerce.Promotions.PromotionStatus"];
            isCumulative?: boolean;
            /** Format: int32 */
            priority?: number;
            channelScope?: string | null;
            /** Format: date-time */
            startsAtUtc?: string;
            /** Format: date-time */
            endsAtUtc?: string | null;
            /** Format: int32 */
            treeVersion?: number;
            /** Format: int32 */
            maxUsageTotal?: number | null;
            /** Format: int32 */
            usedCount?: number;
            /** Format: int32 */
            reservedCount?: number;
            /** Format: int32 */
            maxUsagePerCustomer?: number | null;
            discountKind?: components["schemas"]["eCommerce.Promotions.PromotionDiscountKind"];
            /** Format: double */
            discountValue?: number;
            /** Format: double */
            maxDiscountAmount?: number | null;
            /** Format: double */
            minOrderAmount?: number | null;
            currency?: string | null;
            nodes?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeNodeDto"][] | null;
            limits?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeLimitsDto"];
        };
        "eCommerce.Promotions.Contracts.PromotionDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            kind?: components["schemas"]["eCommerce.Promotions.PromotionKind"];
            status?: components["schemas"]["eCommerce.Promotions.PromotionStatus"];
            isCumulative?: boolean;
            /** Format: int32 */
            priority?: number;
            channelScope?: string | null;
            /** Format: date-time */
            startsAtUtc?: string;
            /** Format: date-time */
            endsAtUtc?: string | null;
            /** Format: int32 */
            treeVersion?: number;
            /** Format: int32 */
            maxUsageTotal?: number | null;
            /** Format: int32 */
            usedCount?: number;
            /** Format: int32 */
            reservedCount?: number;
            /** Format: int32 */
            maxUsagePerCustomer?: number | null;
            discountKind?: components["schemas"]["eCommerce.Promotions.PromotionDiscountKind"];
            /** Format: double */
            discountValue?: number;
            /** Format: double */
            maxDiscountAmount?: number | null;
            /** Format: double */
            minOrderAmount?: number | null;
            currency?: string | null;
        };
        "eCommerce.Promotions.Contracts.PromotionEvaluateInput": {
            /** Format: uuid */
            checkoutSessionId?: string;
            lines?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionCartLine"][] | null;
            channelCode?: string | null;
            currency?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: uuid */
            customerGroupId?: string | null;
            isFirstOrder?: boolean | null;
            voucherCode?: string | null;
        };
        "eCommerce.Promotions.Contracts.PromotionEvaluationResultDto": {
            applied?: boolean;
            /** Format: double */
            discountTotal?: number;
            currency?: string | null;
            breakdown?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionBreakdownItem"][] | null;
            rejectionReason?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionRejectionReason"];
            /** Format: int32 */
            leafVisits?: number;
            /** Format: int32 */
            comparisons?: number;
        };
        "eCommerce.Promotions.Contracts.PromotionListItemDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
            kind?: components["schemas"]["eCommerce.Promotions.PromotionKind"];
            status?: components["schemas"]["eCommerce.Promotions.PromotionStatus"];
            isCumulative?: boolean;
            /** Format: int32 */
            priority?: number;
            channelScope?: string | null;
            /** Format: date-time */
            startsAtUtc?: string;
            /** Format: date-time */
            endsAtUtc?: string | null;
            /** Format: int32 */
            treeVersion?: number;
            /** Format: int32 */
            maxUsageTotal?: number | null;
            /** Format: int32 */
            usedCount?: number;
            /** Format: int32 */
            reservedCount?: number;
            /** Format: int32 */
            maxUsagePerCustomer?: number | null;
            discountKind?: components["schemas"]["eCommerce.Promotions.PromotionDiscountKind"];
            /** Format: double */
            discountValue?: number;
            /** Format: double */
            maxDiscountAmount?: number | null;
            /** Format: double */
            minOrderAmount?: number | null;
            currency?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.Contracts.PromotionRejectionReason": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11;
        "eCommerce.Promotions.Contracts.PromotionRuleCatalogItemDto": {
            systemName?: string | null;
            label?: string | null;
            requiresVerifiedCod?: boolean;
            /** Format: int32 */
            declaredCostFactor?: number;
            /** Format: date-time */
            retiredAtUtc?: string | null;
            isSeeded?: boolean;
        };
        "eCommerce.Promotions.Contracts.PromotionTreeInput": {
            nodes?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionTreeNodeInput"][] | null;
        };
        "eCommerce.Promotions.Contracts.PromotionTreeLimitsDto": {
            /** Format: int32 */
            maxNodes?: number;
            /** Format: int32 */
            maxDepth?: number;
            /** Format: int32 */
            maxLeaves?: number;
            /** Format: int32 */
            maxDeclaredCombinations?: number;
        };
        "eCommerce.Promotions.Contracts.PromotionTreeNodeDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            parentId?: string | null;
            isGroup?: boolean;
            interactionType?: components["schemas"]["eCommerce.Promotions.PromotionConditionGroupType"];
            ruleSystemName?: string | null;
            configJson?: string | null;
            /** Format: int32 */
            sortOrder?: number;
            /** Format: int32 */
            depth?: number;
        };
        "eCommerce.Promotions.Contracts.PromotionTreeNodeInput": {
            /** Format: uuid */
            id?: string | null;
            /** Format: uuid */
            parentId?: string | null;
            isGroup?: boolean;
            interactionType?: components["schemas"]["eCommerce.Promotions.PromotionConditionGroupType"];
            ruleSystemName?: string | null;
            configJson?: string | null;
            /** Format: int32 */
            sortOrder?: number;
            /** Format: int32 */
            depth?: number;
        };
        "eCommerce.Promotions.Contracts.PromotionTreeValidationResultDto": {
            /** Format: int32 */
            nodeCount?: number;
            /** Format: int32 */
            depth?: number;
            /** Format: int32 */
            leafCount?: number;
            /** Format: int32 */
            declaredCost?: number;
            /** Format: int32 */
            maxDeclaredCombinations?: number;
            alreadySaved?: boolean;
            viPham?: string[] | null;
        };
        "eCommerce.Promotions.Contracts.RedemptionDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            promotionId?: string;
            /** Format: uuid */
            voucherCodeId?: string | null;
            /** Format: uuid */
            orderId?: string | null;
            status?: components["schemas"]["eCommerce.Promotions.PromotionRedemptionStatus"];
            /** Format: int32 */
            usageSequence?: number;
            reasonCode?: string | null;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: double */
            discountAmount?: number;
            currency?: string | null;
            /** Format: int32 */
            treeVersion?: number;
            /** Format: date-time */
            evaluatedAtUtc?: string;
            /** Format: date-time */
            expiresAtUtc?: string | null;
        };
        "eCommerce.Promotions.Contracts.SetPromotionStatusInput": {
            status?: components["schemas"]["eCommerce.Promotions.PromotionStatus"];
        };
        "eCommerce.Promotions.Contracts.ValidateVoucherInput": {
            code?: string | null;
            /** Format: uuid */
            checkoutSessionId?: string;
            lines?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionCartLine"][] | null;
            channelCode?: string | null;
            currency?: string | null;
            /** Format: double */
            subtotal?: number;
            /** Format: uuid */
            customerId?: string | null;
            /** Format: uuid */
            customerGroupId?: string | null;
            isFirstOrder?: boolean | null;
        };
        "eCommerce.Promotions.Contracts.VoucherDetailDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            promotionId?: string;
            code?: string | null;
            /** Format: int32 */
            maxUsage?: number;
            /** Format: int32 */
            usedCount?: number;
            /** Format: int32 */
            reservedCount?: number;
            status?: components["schemas"]["eCommerce.Promotions.VoucherCodeStatus"];
            /** Format: int32 */
            remainingUses?: number;
            isExpired?: boolean;
            isExhausted?: boolean;
            currency?: string | null;
            /** Format: date-time */
            startsAtUtc?: string | null;
            /** Format: date-time */
            endsAtUtc?: string | null;
            /** Format: int32 */
            maxUsagePerCustomer?: number | null;
            promotionCode?: string | null;
        };
        "eCommerce.Promotions.Contracts.VoucherDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            promotionId?: string;
            code?: string | null;
            /** Format: int32 */
            maxUsage?: number;
            /** Format: int32 */
            usedCount?: number;
            /** Format: int32 */
            reservedCount?: number;
            status?: components["schemas"]["eCommerce.Promotions.VoucherCodeStatus"];
            /** Format: int32 */
            remainingUses?: number;
            isExpired?: boolean;
            isExhausted?: boolean;
            currency?: string | null;
            /** Format: date-time */
            startsAtUtc?: string | null;
            /** Format: date-time */
            endsAtUtc?: string | null;
        };
        "eCommerce.Promotions.Contracts.VoucherValidationDto": {
            isValid?: boolean;
            /** Format: uuid */
            promotionId?: string | null;
            /** Format: double */
            discountTotal?: number;
            currency?: string | null;
            rejectionReason?: components["schemas"]["eCommerce.Promotions.Contracts.PromotionRejectionReason"];
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.PromotionConditionGroupType": 0 | 1;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.PromotionDiscountKind": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.PromotionKind": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.PromotionRedemptionStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.PromotionStatus": 0 | 1 | 2 | 3 | 4 | 5;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Promotions.VoucherCodeStatus": 0 | 1 | 2;
        "eCommerce.Reconciliation.Dtos.PaymentDiscrepancyDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            runId?: string;
            /** Format: uuid */
            lineId?: string;
            /** Format: uuid */
            paymentTransactionId?: string;
            /** Format: uuid */
            orderId?: string | null;
            providerCode?: string | null;
            merchantReference?: string | null;
            kind?: components["schemas"]["eCommerce.PaymentDiscrepancyKind"];
            severity?: components["schemas"]["eCommerce.PaymentDiscrepancySeverity"];
            /** Format: int64 */
            localAmountMinorUnits?: number | null;
            /** Format: int64 */
            providerAmountMinorUnits?: number | null;
            currency?: string | null;
            status?: components["schemas"]["eCommerce.PaymentDiscrepancyStatus"];
            /** Format: date-time */
            detectedAtUtc?: string;
            /** Format: uuid */
            resolvedBy?: string | null;
            /** Format: date-time */
            resolvedAtUtc?: string | null;
            resolutionNote?: string | null;
            ignoreReason?: string | null;
        };
        "eCommerce.Reconciliation.Dtos.PaymentReconciliationLineDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            runId?: string;
            /** Format: uuid */
            paymentTransactionId?: string;
            providerCode?: string | null;
            merchantReference?: string | null;
            requestId?: string | null;
            status?: components["schemas"]["eCommerce.PaymentReconciliationLineStatus"];
            skipReason?: string | null;
            /** Format: int32 */
            attemptCount?: number;
            /** Format: int32 */
            localStatus?: number;
            /** Format: int64 */
            localAmountMinorUnits?: number;
            providerResponseCode?: string | null;
            providerTransactionStatus?: string | null;
            /** Format: int64 */
            providerAmountMinorUnits?: number | null;
            providerTransactionNo?: string | null;
            /** Format: date-time */
            providerPayDateUtc?: string | null;
            failureCode?: string | null;
            failureMessage?: string | null;
            /** Format: uuid */
            discrepancyId?: string | null;
            /** Format: date-time */
            checkedAtUtc?: string | null;
        };
        "eCommerce.Reconciliation.Dtos.PaymentReconciliationRunDto": {
            /** Format: uuid */
            id?: string;
            status?: components["schemas"]["eCommerce.PaymentReconciliationRunStatus"];
            triggeredBy?: components["schemas"]["eCommerce.PaymentReconciliationTrigger"];
            /** Format: uuid */
            triggeredByUserId?: string | null;
            /** Format: date-time */
            periodFromUtc?: string;
            /** Format: date-time */
            periodToUtc?: string;
            /** Format: date-time */
            startedAtUtc?: string;
            /** Format: date-time */
            finishedAtUtc?: string | null;
            /** Format: int32 */
            lineTotal?: number;
            /** Format: int32 */
            lineMatched?: number;
            /** Format: int32 */
            lineSkipped?: number;
            /** Format: int32 */
            discrepancyCount?: number;
            failureCode?: string | null;
            correlationId?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ReconciliationStatus": 0 | 1 | 2 | 3 | 4;
        "eCommerce.Reporting.BaoCaoDoanhThuDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            /** Format: double */
            tongDoanhThu?: number;
            /** Format: double */
            doanhThuBanLe?: number;
            /** Format: double */
            doanhThuDonHang?: number;
            /** Format: double */
            tongTienVat?: number;
            /** Format: int32 */
            tongSoChungTu?: number;
            daTongHop?: boolean;
            /** Format: date */
            ngayTongHopMoiNhat?: string | null;
            /** Format: date-time */
            asOfUtc?: string | null;
            isStale?: boolean | null;
            dinhNghiaTien?: string | null;
            diem?: components["schemas"]["eCommerce.Reporting.DiemDoanhThuDto"][] | null;
        };
        "eCommerce.Reporting.Channels.ChannelMarginTotalDto": {
            channelCode?: string | null;
            /** Format: int32 */
            grossOrders?: number;
            /** Format: int32 */
            cancelledOrders?: number;
            /** Format: int32 */
            returnedOrders?: number;
            /** Format: double */
            unitsSold?: number;
            /** Format: int32 */
            revenueOrderCount?: number;
            /** Format: double */
            grossRevenueAmount?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            shippingCollectedAmount?: number;
            /** Format: double */
            channelFeeEstimatedAmount?: number | null;
            /** Format: double */
            channelFeeActualAmount?: number | null;
            /** Format: double */
            netRevenueAmount?: number;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            aovAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
            costMissing?: boolean;
            /** Format: int32 */
            costMissingCellCount?: number;
            settlementPending?: boolean;
            codUnreconciled?: boolean;
            hasUnclassifiedTaxSku?: boolean;
            currency?: string | null;
            /** Format: double */
            grossMargin1Amount?: number | null;
            /** Format: double */
            grossMargin2Amount?: number | null;
        };
        "eCommerce.Reporting.Channels.ChannelPerformanceDto": {
            /** Format: date */
            businessDate?: string;
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            channelShopName?: string | null;
            /** Format: int32 */
            grossOrders?: number;
            /** Format: int32 */
            cancelledOrders?: number;
            /** Format: int32 */
            returnedOrders?: number;
            /** Format: double */
            unitsSold?: number;
            /** Format: int32 */
            revenueOrderCount?: number;
            /** Format: double */
            grossRevenueAmount?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            shippingCollectedAmount?: number;
            /** Format: double */
            channelFeeEstimatedAmount?: number | null;
            /** Format: double */
            channelFeeActualAmount?: number | null;
            /** Format: double */
            netRevenueAmount?: number;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            aovAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
            costMissing?: boolean;
            settlementPending?: boolean;
            codUnreconciled?: boolean;
            /** Format: int32 */
            unclassifiedTaxSkuCount?: number;
            currency?: string | null;
        };
        "eCommerce.Reporting.Channels.ChannelPerformanceMarginDto": {
            /** Format: date */
            businessDate?: string;
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
            channelShopName?: string | null;
            /** Format: int32 */
            grossOrders?: number;
            /** Format: int32 */
            cancelledOrders?: number;
            /** Format: int32 */
            returnedOrders?: number;
            /** Format: double */
            unitsSold?: number;
            /** Format: int32 */
            revenueOrderCount?: number;
            /** Format: double */
            grossRevenueAmount?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            shippingCollectedAmount?: number;
            /** Format: double */
            channelFeeEstimatedAmount?: number | null;
            /** Format: double */
            channelFeeActualAmount?: number | null;
            /** Format: double */
            netRevenueAmount?: number;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            aovAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
            costMissing?: boolean;
            settlementPending?: boolean;
            codUnreconciled?: boolean;
            /** Format: int32 */
            unclassifiedTaxSkuCount?: number;
            currency?: string | null;
            /** Format: double */
            grossMargin1Amount?: number | null;
            /** Format: double */
            grossMargin2Amount?: number | null;
        };
        "eCommerce.Reporting.Channels.ChannelPerformanceMarginPageDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            /** Format: date-time */
            lastSuccessAtUtc?: string | null;
            isIntraday?: boolean;
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            /** Format: int64 */
            totalCount?: number;
            items?: components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceMarginDto"][] | null;
        };
        "eCommerce.Reporting.Channels.ChannelPerformancePageDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            /** Format: date-time */
            lastSuccessAtUtc?: string | null;
            isIntraday?: boolean;
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            /** Format: int64 */
            totalCount?: number;
            items?: components["schemas"]["eCommerce.Reporting.Channels.ChannelPerformanceDto"][] | null;
        };
        "eCommerce.Reporting.Channels.ChannelPerformanceSummaryDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            /** Format: date-time */
            lastSuccessAtUtc?: string | null;
            isIntraday?: boolean;
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            total?: components["schemas"]["eCommerce.Reporting.Channels.ChannelTotalDto"];
            channels?: components["schemas"]["eCommerce.Reporting.Channels.ChannelTotalDto"][] | null;
        };
        "eCommerce.Reporting.Channels.ChannelPerformanceSummaryMarginDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            /** Format: date-time */
            lastSuccessAtUtc?: string | null;
            isIntraday?: boolean;
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            total?: components["schemas"]["eCommerce.Reporting.Channels.ChannelMarginTotalDto"];
            channels?: components["schemas"]["eCommerce.Reporting.Channels.ChannelMarginTotalDto"][] | null;
        };
        "eCommerce.Reporting.Channels.ChannelTotalDto": {
            channelCode?: string | null;
            /** Format: int32 */
            grossOrders?: number;
            /** Format: int32 */
            cancelledOrders?: number;
            /** Format: int32 */
            returnedOrders?: number;
            /** Format: double */
            unitsSold?: number;
            /** Format: int32 */
            revenueOrderCount?: number;
            /** Format: double */
            grossRevenueAmount?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            shippingCollectedAmount?: number;
            /** Format: double */
            channelFeeEstimatedAmount?: number | null;
            /** Format: double */
            channelFeeActualAmount?: number | null;
            /** Format: double */
            netRevenueAmount?: number;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            aovAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
            costMissing?: boolean;
            /** Format: int32 */
            costMissingCellCount?: number;
            settlementPending?: boolean;
            codUnreconciled?: boolean;
            hasUnclassifiedTaxSku?: boolean;
            currency?: string | null;
        };
        "eCommerce.Reporting.Channels.ChannelTrendMarginPointDto": {
            channelCode?: string | null;
            /** Format: int32 */
            grossOrders?: number;
            /** Format: int32 */
            cancelledOrders?: number;
            /** Format: int32 */
            returnedOrders?: number;
            /** Format: double */
            unitsSold?: number;
            /** Format: int32 */
            revenueOrderCount?: number;
            /** Format: double */
            grossRevenueAmount?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            shippingCollectedAmount?: number;
            /** Format: double */
            channelFeeEstimatedAmount?: number | null;
            /** Format: double */
            channelFeeActualAmount?: number | null;
            /** Format: double */
            netRevenueAmount?: number;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            aovAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
            costMissing?: boolean;
            /** Format: int32 */
            costMissingCellCount?: number;
            settlementPending?: boolean;
            codUnreconciled?: boolean;
            hasUnclassifiedTaxSku?: boolean;
            currency?: string | null;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            /** Format: double */
            grossMargin1Amount?: number | null;
            /** Format: double */
            grossMargin2Amount?: number | null;
        };
        "eCommerce.Reporting.Channels.ChannelTrendPointDto": {
            channelCode?: string | null;
            /** Format: int32 */
            grossOrders?: number;
            /** Format: int32 */
            cancelledOrders?: number;
            /** Format: int32 */
            returnedOrders?: number;
            /** Format: double */
            unitsSold?: number;
            /** Format: int32 */
            revenueOrderCount?: number;
            /** Format: double */
            grossRevenueAmount?: number;
            /** Format: double */
            discountAmount?: number;
            /** Format: double */
            taxAmount?: number;
            /** Format: double */
            shippingCollectedAmount?: number;
            /** Format: double */
            channelFeeEstimatedAmount?: number | null;
            /** Format: double */
            channelFeeActualAmount?: number | null;
            /** Format: double */
            netRevenueAmount?: number;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            aovAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
            costMissing?: boolean;
            /** Format: int32 */
            costMissingCellCount?: number;
            settlementPending?: boolean;
            codUnreconciled?: boolean;
            hasUnclassifiedTaxSku?: boolean;
            currency?: string | null;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
        };
        "eCommerce.Reporting.Channels.ExportChannelPerformanceInput": {
            /** Format: date */
            tuNgay?: string | null;
            /** Format: date */
            denNgay?: string | null;
            channelCode?: string | null;
            /** Format: uuid */
            channelShopId?: string | null;
        };
        "eCommerce.Reporting.ChayTongHopInput": {
            /** Format: date */
            tuNgay?: string | null;
            /** Format: date */
            denNgay?: string | null;
            ghiAnhTonKho?: boolean;
        };
        "eCommerce.Reporting.ClosePeriodInput": {
            /** Format: date */
            fromDate?: string;
            /** Format: date */
            toDate?: string;
            reason?: string | null;
        };
        "eCommerce.Reporting.DataQualityReportDto": {
            /** Format: int32 */
            costMissingCount?: number;
            /** Format: int32 */
            taxSnapshotMissingCount?: number;
            /** Format: int32 */
            settlementPendingCount?: number;
            /** Format: int32 */
            shippingFeeMissingCount?: number;
            /** Format: int32 */
            channelFeeMissingCount?: number;
        };
        "eCommerce.Reporting.DiemDoanhThuDto": {
            nhan?: string | null;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            /** Format: double */
            doanhThuBanLe?: number;
            /** Format: double */
            doanhThuDonHang?: number;
            /** Format: double */
            tongDoanhThu?: number;
            /** Format: double */
            tienVat?: number;
            /** Format: int32 */
            soChungTu?: number;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.DonViXuHuong": 0 | 1 | 2;
        "eCommerce.Reporting.DongTonKhoDto": {
            /** Format: uuid */
            warehouseId?: string;
            kho?: string | null;
            /** Format: int32 */
            soSku?: number;
            /** Format: double */
            onHand?: number;
            /** Format: double */
            khaDung?: number;
            /** Format: double */
            tamGiu?: number;
        };
        "eCommerce.Reporting.DriftDongDto": {
            /** Format: date */
            factDate?: string;
            projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
            mismatchKind?: components["schemas"]["eCommerce.Reporting.RepMismatchKind"];
            factKey?: string | null;
            /** Format: double */
            expectedValue?: number | null;
            /** Format: double */
            actualValue?: number | null;
            /** Format: double */
            delta?: number | null;
        };
        "eCommerce.Reporting.DriftNgayDto": {
            /** Format: date */
            factDate?: string;
            projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
        };
        "eCommerce.Reporting.DriftReportDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            /** Format: int32 */
            soNgayDaSo?: number;
            /** Format: int32 */
            soDongLech?: number;
            biCatTran?: boolean;
            ngayKhongSoDuoc?: components["schemas"]["eCommerce.Reporting.DriftNgayDto"][] | null;
            items?: components["schemas"]["eCommerce.Reporting.DriftDongDto"][] | null;
        };
        "eCommerce.Reporting.GrossMarginBridgeDto": {
            /** Format: double */
            tongLineGrossMarginAmount?: number;
            /** Format: double */
            documentDiscountTotal?: number;
            /** Format: double */
            channelFeeAmount?: number;
            /** Format: double */
            shippingFeeActualAmount?: number;
            /** Format: double */
            grossProfitAmount?: number;
        };
        "eCommerce.Reporting.GrossMarginPointDto": {
            /** Format: double */
            revenueNet?: number;
            /** Format: double */
            documentDiscountTotal?: number;
            /** Format: double */
            costAmount?: number | null;
            /** Format: double */
            channelFeeAmount?: number | null;
            /** Format: double */
            shippingFeeActualAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number | null;
            /** Format: int32 */
            channelFeeMissingCount?: number | null;
            /** Format: int32 */
            orderDocumentCount?: number;
            /** Format: double */
            grossProfitAmount?: number | null;
            /** Format: double */
            grossMarginPercent?: number | null;
            costMissing?: boolean;
            settlementPending?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeGrossMargin?: boolean;
            orderLevelFeesNotAllocated?: boolean;
            nhan?: string | null;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
        };
        "eCommerce.Reporting.GrossMarginReportDto": {
            /** Format: double */
            revenueNet?: number;
            /** Format: double */
            documentDiscountTotal?: number;
            /** Format: double */
            costAmount?: number | null;
            /** Format: double */
            channelFeeAmount?: number | null;
            /** Format: double */
            shippingFeeActualAmount?: number | null;
            /** Format: int32 */
            shippingFeeMissingCount?: number | null;
            /** Format: int32 */
            channelFeeMissingCount?: number | null;
            /** Format: int32 */
            orderDocumentCount?: number;
            /** Format: double */
            grossProfitAmount?: number | null;
            /** Format: double */
            grossMarginPercent?: number | null;
            costMissing?: boolean;
            settlementPending?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeGrossMargin?: boolean;
            orderLevelFeesNotAllocated?: boolean;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            daTongHop?: boolean;
            diem?: components["schemas"]["eCommerce.Reporting.GrossMarginPointDto"][] | null;
            hangSku?: components["schemas"]["eCommerce.Reporting.GrossMarginSkuDto"][] | null;
            /** Format: int32 */
            tongSoSku?: number;
            cauNoi?: components["schemas"]["eCommerce.Reporting.GrossMarginBridgeDto"];
        };
        "eCommerce.Reporting.GrossMarginSkuDto": {
            sku?: string | null;
            /** Format: double */
            quantity?: number;
            /** Format: double */
            lineAmountTotal?: number;
            /** Format: double */
            costAmount?: number | null;
            costMissing?: boolean;
            /** Format: double */
            lineGrossMarginAmount?: number | null;
            /** Format: double */
            grossProfitAmount?: number | null;
            orderLevelFeesNotAllocated?: boolean;
        };
        "eCommerce.Reporting.Inventory.ExportInventoryTurnoverInput": {
            loaiKy?: components["schemas"]["eCommerce.Reporting.LoaiKyVongQuay"];
            /** Format: date */
            ngay?: string | null;
            /** Format: uuid */
            warehouseId?: string | null;
            sku?: string | null;
            movementClass?: components["schemas"]["eCommerce.Reporting.MovementClass"];
        };
        "eCommerce.Reporting.Inventory.InventoryAgingDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            periodNotEnded?: boolean;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            total?: components["schemas"]["eCommerce.Reporting.Inventory.InventoryAgingTotalDto"];
        };
        "eCommerce.Reporting.Inventory.InventoryAgingTotalDto": {
            /** Format: double */
            closingOnHand?: number;
            /** Format: double */
            age0To30Qty?: number;
            /** Format: double */
            age31To60Qty?: number;
            /** Format: double */
            age61To90Qty?: number;
            /** Format: double */
            age91To180Qty?: number;
            /** Format: double */
            ageOver180Qty?: number;
            /** Format: double */
            unknownAgeQty?: number;
        };
        "eCommerce.Reporting.Inventory.InventoryDailySnapshotDto": {
            /** Format: date */
            businessDate?: string;
            /** Format: uuid */
            warehouseId?: string;
            sku?: string | null;
            /** Format: double */
            openingQty?: number;
            /** Format: double */
            receiptQty?: number;
            /** Format: double */
            saleQty?: number;
            /** Format: double */
            returnQty?: number;
            /** Format: double */
            adjustmentDelta?: number;
            /** Format: double */
            transferInQty?: number;
            /** Format: double */
            transferOutQty?: number;
            /** Format: double */
            closingOnHand?: number;
            /** Format: double */
            closingReserved?: number;
            /** Format: double */
            closingAvailable?: number;
            /** Format: date-time */
            lastAggregatedAtUtc?: string;
        };
        "eCommerce.Reporting.Inventory.InventoryDailySnapshotPageDto": {
            items?: components["schemas"]["eCommerce.Reporting.Inventory.InventoryDailySnapshotDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            periodNotEnded?: boolean;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
        };
        "eCommerce.Reporting.Inventory.InventoryReportWarehouseDto": {
            /** Format: uuid */
            id?: string;
            code?: string | null;
            name?: string | null;
        };
        "eCommerce.Reporting.Inventory.InventoryTurnoverCostDto": {
            /** Format: date */
            periodStart?: string;
            /** Format: date */
            periodEnd?: string;
            /** Format: uuid */
            warehouseId?: string;
            sku?: string | null;
            /** Format: double */
            openingQty?: number;
            /** Format: double */
            closingQty?: number;
            /** Format: double */
            averageQty?: number;
            /** Format: double */
            turnoverRatio?: number | null;
            /** Format: int32 */
            daysOfInventory?: number | null;
            movementClass?: components["schemas"]["eCommerce.Reporting.MovementClass"];
            /** Format: int32 */
            coveredDays?: number;
            costMissing?: boolean;
            /** Format: int32 */
            factLinesWithoutWarehouse?: number;
            /** Format: double */
            cogsAmount?: number | null;
            /** Format: double */
            openingValueAmount?: number | null;
            /** Format: double */
            closingValueAmount?: number | null;
            /** Format: double */
            inventoryValueAmount?: number | null;
            currency?: string | null;
        };
        "eCommerce.Reporting.Inventory.InventoryTurnoverCostPageDto": {
            items?: components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverCostDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            periodNotEnded?: boolean;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
        };
        "eCommerce.Reporting.Inventory.InventoryTurnoverDto": {
            /** Format: date */
            periodStart?: string;
            /** Format: date */
            periodEnd?: string;
            /** Format: uuid */
            warehouseId?: string;
            sku?: string | null;
            /** Format: double */
            openingQty?: number;
            /** Format: double */
            closingQty?: number;
            /** Format: double */
            averageQty?: number;
            /** Format: double */
            turnoverRatio?: number | null;
            /** Format: int32 */
            daysOfInventory?: number | null;
            movementClass?: components["schemas"]["eCommerce.Reporting.MovementClass"];
            /** Format: int32 */
            coveredDays?: number;
            costMissing?: boolean;
            /** Format: int32 */
            factLinesWithoutWarehouse?: number;
        };
        "eCommerce.Reporting.Inventory.InventoryTurnoverPageDto": {
            items?: components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            periodNotEnded?: boolean;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
        };
        "eCommerce.Reporting.Inventory.SlowMovingStockCostPageDto": {
            items?: components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverCostDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            periodNotEnded?: boolean;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            /** Format: int32 */
            unclassifiedSkuCount?: number;
        };
        "eCommerce.Reporting.Inventory.SlowMovingStockPageDto": {
            items?: components["schemas"]["eCommerce.Reporting.Inventory.InventoryTurnoverDto"][] | null;
            /** Format: int64 */
            totalCount?: number;
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            periodNotEnded?: boolean;
            latestRunStatus?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            readModelBeforeGrossMargin?: boolean;
            feesNotAggregated?: boolean;
            readModelBeforeChannelReport?: boolean;
            hasOpenMismatch?: boolean;
            /** Format: int32 */
            unclassifiedSkuCount?: number;
        };
        "eCommerce.Reporting.KetQuaDoiChieuDto": {
            /** Format: int32 */
            soNgayDaSo?: number;
            /** Format: int32 */
            soDongLech?: number;
            /** Format: int32 */
            soDongLechMoi?: number;
            /** Format: int32 */
            soDongDaDong?: number;
        };
        "eCommerce.Reporting.KetQuaTongHopDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            /** Format: int32 */
            soNgay?: number;
            rong?: boolean;
            /** Format: int32 */
            soDongSuKien?: number;
            /** Format: int32 */
            soDongTongHop?: number;
            /** Format: int32 */
            soAnhTonKho?: number;
            /** Format: date */
            mocBanLe?: string | null;
            /** Format: date */
            mocDonHang?: string | null;
            /** Format: date */
            mocTonKho?: string | null;
        };
        "eCommerce.Reporting.KyChotDto": {
            /** Format: uuid */
            id?: string;
            /** Format: date */
            fromDate?: string;
            /** Format: date */
            toDate?: string;
            status?: components["schemas"]["eCommerce.Reporting.RepPeriodStatus"];
            snapshotHash?: string | null;
            /** Format: uuid */
            closedBy?: string | null;
            /** Format: date-time */
            closedAtUtc?: string | null;
            closeReason?: string | null;
            /** Format: uuid */
            reopenedBy?: string | null;
            reopenReason?: string | null;
            /** Format: date-time */
            reopenedAtUtc?: string | null;
            alreadyClosed?: boolean;
        };
        "eCommerce.Reporting.KyChotPageDto": {
            /** Format: int64 */
            totalCount?: number;
            items?: components["schemas"]["eCommerce.Reporting.KyChotDto"][] | null;
        };
        "eCommerce.Reporting.LanChayDto": {
            /** Format: uuid */
            id?: string;
            jobName?: string | null;
            projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
            status?: components["schemas"]["eCommerce.Reporting.RepRunStatus"];
            /** Format: date */
            fromDate?: string;
            /** Format: date */
            toDate?: string;
            /** Format: int32 */
            windowsTotal?: number;
            /** Format: int32 */
            windowsDone?: number;
            /** Format: date */
            checkpointDate?: string | null;
            /** Format: int64 */
            rowsWritten?: number;
            reason?: string | null;
            /** Format: uuid */
            requestedBy?: string | null;
            /** Format: date-time */
            startedAtUtc?: string | null;
            /** Format: date-time */
            finishedAtUtc?: string | null;
            hostName?: string | null;
            lastErrorCode?: string | null;
            alreadyRequested?: boolean;
        };
        "eCommerce.Reporting.LanChayPageDto": {
            /** Format: int64 */
            totalCount?: number;
            items?: components["schemas"]["eCommerce.Reporting.LanChayDto"][] | null;
        };
        "eCommerce.Reporting.LechSoDto": {
            /** Format: uuid */
            id?: string;
            /** Format: date */
            factDate?: string;
            projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
            mismatchKind?: components["schemas"]["eCommerce.Reporting.RepMismatchKind"];
            factKey?: string | null;
            /** Format: double */
            expectedValue?: number | null;
            /** Format: double */
            actualValue?: number | null;
            /** Format: double */
            delta?: number | null;
            autoCorrected?: boolean;
            /** Format: date-time */
            detectedAtUtc?: string;
            /** Format: date-time */
            resolvedAtUtc?: string | null;
        };
        "eCommerce.Reporting.LechSoPageDto": {
            /** Format: int64 */
            totalCount?: number;
            items?: components["schemas"]["eCommerce.Reporting.LechSoDto"][] | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.LoaiKyVongQuay": 0 | 1 | 2;
        "eCommerce.Reporting.MatHangSapHetDto": {
            /** Format: uuid */
            warehouseId?: string;
            kho?: string | null;
            sku?: string | null;
            /** Format: double */
            onHand?: number;
            /** Format: double */
            khaDung?: number;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.MovementClass": 0 | 1 | 2 | 3 | 4;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.NguonBaoCao": 0 | 1 | 2;
        "eCommerce.Reporting.NhomTrangThaiDonDto": {
            trangThai?: string | null;
            /** Format: int32 */
            soDon?: number;
            /** Format: double */
            giaTriDon?: number;
        };
        "eCommerce.Reporting.ReopenPeriodInput": {
            /** Format: uuid */
            periodId?: string;
            reason?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.RepMismatchKind": 0 | 1 | 2 | 3 | 4 | 5 | 6;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.RepPeriodStatus": 0 | 1 | 2 | 3;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.RepProjection": 0 | 1 | 2 | 3 | 4;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Reporting.RepRunStatus": 0 | 1 | 2 | 3 | 4 | 5;
        "eCommerce.Reporting.RunReconciliationInput": {
            /** Format: date */
            fromDate?: string;
            /** Format: date */
            toDate?: string;
            projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
        };
        "eCommerce.Reporting.StartRebuildInput": {
            /** Format: date */
            fromDate?: string;
            /** Format: date */
            toDate?: string;
            projection?: components["schemas"]["eCommerce.Reporting.RepProjection"];
            reason?: string | null;
        };
        "eCommerce.Reporting.TongQuanDashboardDto": {
            /** Format: date */
            ngay?: string;
            /** Format: double */
            doanhThuHomNay?: number;
            /** Format: double */
            doanhThuBanLeHomNay?: number;
            /** Format: double */
            doanhThuDonHangHomNay?: number;
            /** Format: int32 */
            soHoaDonBanLeHomNay?: number;
            /** Format: int32 */
            soDonHangHomNay?: number;
            /** Format: double */
            tongKhaDung?: number;
            /** Format: int32 */
            soSkuSapHet?: number;
            /** Format: date */
            ngayTonKhoMoiNhat?: string | null;
            /** Format: date */
            ngayTongHopMoiNhat?: string | null;
            dinhNghiaTien?: string | null;
        };
        "eCommerce.Reporting.TongQuanDonHangDto": {
            /** Format: date */
            tuNgay?: string;
            /** Format: date */
            denNgay?: string;
            /** Format: int32 */
            tongDon?: number;
            /** Format: int32 */
            soDonHuy?: number;
            /** Format: double */
            giaTriDon?: number;
            theoTrangThai?: components["schemas"]["eCommerce.Reporting.NhomTrangThaiDonDto"][] | null;
        };
        "eCommerce.Reporting.TongQuanTonKhoDto": {
            /** Format: date */
            ngayChup?: string | null;
            daCoDuLieu?: boolean;
            /** Format: int32 */
            soKho?: number;
            /** Format: int32 */
            soSku?: number;
            /** Format: double */
            tongOnHand?: number;
            /** Format: double */
            tongKhaDung?: number;
            /** Format: double */
            tongTamGiu?: number;
            theoKho?: components["schemas"]["eCommerce.Reporting.DongTonKhoDto"][] | null;
            sapHet?: components["schemas"]["eCommerce.Reporting.MatHangSapHetDto"][] | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ReturnStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6;
        "eCommerce.Sales.Dtos.ChotTienHoanInput": {
            lyDo?: string | null;
        };
        "eCommerce.Sales.Dtos.CreateOrderReturnInput": {
            /** Format: uuid */
            orderId?: string;
            /** Format: uuid */
            warehouseId?: string;
            reasonCode: string;
            reasonText?: string | null;
            idempotencyKey: string;
            lines: components["schemas"]["eCommerce.Sales.Dtos.CreateOrderReturnLineInput"][];
        };
        "eCommerce.Sales.Dtos.CreateOrderReturnLineInput": {
            /** Format: uuid */
            orderLineId?: string;
            /** Format: int32 */
            quantity?: number;
        };
        "eCommerce.Sales.Dtos.GhiNhanHoanTienInput": {
            /** Format: int32 */
            attemptNo?: number;
            evidenceReference?: string | null;
            /** Format: double */
            soTien?: number;
        };
        "eCommerce.Sales.Dtos.HoanQuaCongInput": {
            /** Format: int32 */
            attemptNo?: number;
            /** Format: double */
            soTien?: number;
        };
        "eCommerce.Sales.Dtos.LyDoTraHangInput": {
            lyDo: string;
        };
        "eCommerce.Sales.Dtos.OrderRefundDto": {
            /** Format: uuid */
            id?: string;
            /** Format: int32 */
            attemptNo?: number;
            /** Format: double */
            amount?: number;
            currency?: string | null;
            status?: string | null;
            method?: string | null;
            providerCode?: string | null;
            providerRefundId?: string | null;
            evidenceReference?: string | null;
            failureCode?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
        };
        "eCommerce.Sales.Dtos.OrderReturnDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            orderId?: string;
            orderNumber?: string | null;
            /** Format: date-time */
            creationTime?: string;
            returnNumber?: string | null;
            channelCode?: string | null;
            status?: string | null;
            goodsStatus?: string | null;
            refundStatus?: string | null;
            reasonCode?: string | null;
            reasonText?: string | null;
            /** Format: uuid */
            warehouseId?: string;
            refundMethod?: string | null;
            /** Format: double */
            refundedAmount?: number;
            /** Format: double */
            refundProposedAmount?: number;
            /** Format: double */
            taxRefundedAmount?: number;
            /** Format: int32 */
            lastRefundAttemptNo?: number | null;
            refundCurrency?: string | null;
            /** Format: int64 */
            version?: number;
            /** Format: date-time */
            receivedAtUtc?: string | null;
            /** Format: int32 */
            lastReceiptRevision?: number | null;
            alreadyExists?: boolean;
            gatewayRefundEnabled?: boolean;
            gatewayRefundAttemptsExhausted?: boolean;
            lines?: components["schemas"]["eCommerce.Sales.Dtos.OrderReturnLineDto"][] | null;
            refunds?: components["schemas"]["eCommerce.Sales.Dtos.OrderRefundDto"][] | null;
        };
        "eCommerce.Sales.Dtos.OrderReturnHistoryDto": {
            /** Format: uuid */
            id?: string;
            axis?: string | null;
            fromStatus?: string | null;
            toStatus?: string | null;
            actorType?: string | null;
            /** Format: uuid */
            actorId?: string | null;
            reasonCode?: string | null;
            reasonText?: string | null;
            correlationId?: string | null;
            /** Format: int64 */
            versionAfter?: number;
            /** Format: date-time */
            occurredAtUtc?: string;
        };
        "eCommerce.Sales.Dtos.OrderReturnLineDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            orderLineId?: string;
            sku?: string | null;
            /** Format: int32 */
            quantity?: number;
            /** Format: int32 */
            receivedQuantity?: number;
            disposition?: string | null;
            /** Format: double */
            refundAmount?: number;
            /** Format: double */
            taxAmount?: number | null;
            /** Format: int32 */
            orderLineQuantity?: number;
        };
        "eCommerce.Sales.Dtos.ReceiveOrderReturnInput": {
            /** Format: int32 */
            receiptRevision?: number;
            lines: components["schemas"]["eCommerce.Sales.Dtos.ReceiveOrderReturnLineInput"][];
        };
        "eCommerce.Sales.Dtos.ReceiveOrderReturnLineInput": {
            /** Format: uuid */
            returnLineId?: string;
            /** Format: int32 */
            receivedQuantity?: number;
            disposition?: string | null;
        };
        "eCommerce.Sales.MarkReconciledInput": {
            channelCode?: string | null;
            externalOrderId?: string | null;
            reason?: string | null;
        };
        "eCommerce.Sales.MarketplaceIntakeDto": {
            channelCode?: string | null;
            externalOrderId?: string | null;
            /** Format: uuid */
            orderId?: string | null;
            /** Format: int64 */
            appliedSourceVersion?: number | null;
            /** Format: date-time */
            appliedSourceUpdatedAtUtc?: string | null;
            appliedPayloadHash?: string | null;
            gapSuspected?: boolean;
            /** Format: date-time */
            lastReceivedAtUtc?: string;
            /** Format: date-time */
            lastReconciledAtUtc?: string | null;
            correlationId?: string | null;
            skipReason?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Carriers.CarrierAddressModel": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Carriers.ShippingRateSource": 0 | 1;
        "eCommerce.ShippingHub.Shipments.CarrierDto": {
            /** Format: uuid */
            id?: string;
            providerCode?: string | null;
            displayName?: string | null;
            isEnabled?: boolean;
            addressModel?: components["schemas"]["eCommerce.ShippingHub.Carriers.CarrierAddressModel"];
        };
        "eCommerce.ShippingHub.Shipments.CarrierStatusMappingDto": {
            /** Format: uuid */
            id?: string;
            isShared?: boolean;
            providerCode?: string | null;
            providerStatusCode?: string | null;
            internalStatus?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            isConfirmedByCarrier?: boolean;
            note?: string | null;
            /** Format: date */
            effectiveFrom?: string;
            /** Format: date */
            effectiveTo?: string | null;
            /** Format: uuid */
            approvedBy?: string | null;
            /** Format: date-time */
            approvedAtUtc?: string | null;
        };
        "eCommerce.ShippingHub.Shipments.CodAdjustmentDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            shipmentId?: string;
            /** Format: int32 */
            attemptNo?: number;
            status?: components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentStatus"];
            /** Format: double */
            oldCodAmount?: number;
            /** Format: double */
            newCodAmount?: number;
            currency?: string | null;
            reason?: string | null;
            requiresOtp?: boolean;
            /** Format: date-time */
            otpExpiresAtUtc?: string | null;
            /** Format: int32 */
            otpAttemptCount?: number;
            /** Format: uuid */
            requestedBy?: string;
            /** Format: date-time */
            requestedAtUtc?: string;
            /** Format: uuid */
            approvedBy?: string | null;
            /** Format: date-time */
            approvedAtUtc?: string | null;
            /** Format: uuid */
            closedBy?: string | null;
            /** Format: date-time */
            closedAtUtc?: string | null;
            /** Format: date-time */
            confirmedAtUtc?: string | null;
            failureCode?: string | null;
            failureReason?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.CodAdjustmentStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8;
        "eCommerce.ShippingHub.Shipments.CodReasonDto": {
            reason?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.CodReconcileOutcome": 0 | 1 | 2 | 3 | 4 | 5;
        "eCommerce.ShippingHub.Shipments.CodReconcileResultDto": {
            /** Format: uuid */
            shipmentId?: string;
            outcome?: components["schemas"]["eCommerce.ShippingHub.Shipments.CodReconcileOutcome"];
            adjustment?: components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
        };
        "eCommerce.ShippingHub.Shipments.CreateShipmentDto": {
            note?: string | null;
        };
        "eCommerce.ShippingHub.Shipments.DiscrepancyDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            shipmentId?: string;
            runId?: string | null;
            kind?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentDiscrepancyKind"];
            expectedStatus?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            actualStatus?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            /** Format: double */
            expectedAmount?: number | null;
            /** Format: double */
            actualAmount?: number | null;
            currency?: string | null;
            actualCurrency?: string | null;
            /** Format: date-time */
            detectedAtUtc?: string;
            /** Format: date-time */
            lastSeenAtUtc?: string;
            /** Format: date-time */
            resolvedAtUtc?: string | null;
            resolutionNote?: string | null;
        };
        "eCommerce.ShippingHub.Shipments.EstimateCartShippingFeeDto": {
            /** Format: uuid */
            addressId: string;
            /** Format: int32 */
            totalWeightGrams?: number;
        };
        "eCommerce.ShippingHub.Shipments.EstimateOrderShippingFeeDto": {
            /** Format: uuid */
            orderId: string;
        };
        "eCommerce.ShippingHub.Shipments.ImportShippingRateRowDto": {
            providerServiceId: string;
            fromProvinceCode: string;
            toProvinceCode?: string | null;
            /** Format: int32 */
            weightFromGrams?: number;
            /** Format: int32 */
            weightToGrams?: number | null;
            /** Format: double */
            baseFee?: number;
            baseFeeCurrency: string;
            /** Format: double */
            extraFeePerKg?: number | null;
            /** Format: date */
            effectiveFrom?: string;
            /** Format: date */
            effectiveTo?: string | null;
        };
        "eCommerce.ShippingHub.Shipments.ImportShippingRatesDto": {
            providerCode: string;
            rows: components["schemas"]["eCommerce.ShippingHub.Shipments.ImportShippingRateRowDto"][];
        };
        "eCommerce.ShippingHub.Shipments.ImportShippingRatesResultDto": {
            alreadyImported?: boolean;
            contentHash?: string | null;
            /** Format: int32 */
            totalRows?: number;
            /** Format: int32 */
            inserted?: number;
            /** Format: int32 */
            skippedExisting?: number;
        };
        "eCommerce.ShippingHub.Shipments.ReconcileResultDto": {
            /** Format: uuid */
            shipmentId?: string;
            outcome?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentReconcileOutcome"];
            status?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            pendingConfirmStatus?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            runId?: string | null;
            failureCode?: string | null;
            isReplay?: boolean;
        };
        "eCommerce.ShippingHub.Shipments.RequestCodAdjustmentDto": {
            requestKey?: string | null;
            /** Format: double */
            newCodAmount: number;
            currency?: string | null;
            reason?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentAttemptResult": 0 | 1 | 2 | 3 | 4;
        "eCommerce.ShippingHub.Shipments.ShipmentCodDto": {
            /** Format: uuid */
            shipmentId?: string;
            /** Format: double */
            codAmount?: number;
            codCurrency?: string | null;
            /** Format: date-time */
            codLastConfirmedAtUtc?: string | null;
            collectionStatus?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentCodRecordStatus"];
            /** Format: date-time */
            collectedAtUtc?: string | null;
            openAdjustment?: components["schemas"]["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentCodRecordStatus": 0 | 1 | 2 | 3 | 4;
        "eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            shipmentId?: string;
            /** Format: int32 */
            attemptNo?: number;
            clientOrderCode?: string | null;
            result?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentAttemptResult"];
            providerTrackingCode?: string | null;
            failureCode?: string | null;
            failureMessage?: string | null;
            /** Format: int32 */
            durationMs?: number;
            correlationId?: string | null;
            /** Format: date-time */
            occurredAtUtc?: string;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentDiscrepancyKind": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7;
        "eCommerce.ShippingHub.Shipments.ShipmentDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            orderId?: string;
            orderNumber?: string | null;
            channelCode?: string | null;
            providerCode?: string | null;
            /** Format: int32 */
            generation?: number;
            clientOrderCode?: string | null;
            providerTrackingCode?: string | null;
            status?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            statusSource?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatusSource"];
            /** Format: double */
            shippingFee?: number | null;
            shippingFeeCurrency?: string | null;
            /** Format: double */
            estimatedShippingFee?: number | null;
            /** Format: double */
            codAmount?: number;
            codCurrency?: string | null;
            /** Format: int32 */
            submitAttemptCount?: number;
            /** Format: int32 */
            totalWeightGrams?: number | null;
            /** Format: date-time */
            slaDueAtUtc?: string | null;
            failureCode?: string | null;
            failureReason?: string | null;
            /** Format: date-time */
            createdAtUtc?: string;
            canCancel?: boolean;
        };
        "eCommerce.ShippingHub.Shipments.ShipmentEventDto": {
            /** Format: uuid */
            id?: string;
            status?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentEventStatus"];
            mappedStatus?: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            providerStatusCode?: string | null;
            /** Format: date-time */
            providerOccurredAtUtc?: string | null;
            /** Format: date-time */
            receivedAtUtc?: string;
            /** Format: date-time */
            processedAtUtc?: string | null;
            failureCode?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentEventStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentReconcileOutcome": 0 | 1 | 2 | 3 | 4 | 5 | 6;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentStatus": 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.ShippingHub.Shipments.ShipmentStatusSource": 0 | 1 | 2 | 3 | 4;
        "eCommerce.ShippingHub.Shipments.ShippingFeeEstimateDto": {
            /** Format: double */
            fee?: number | null;
            currencyCode?: string | null;
            isEstimate?: boolean;
            providerCode?: string | null;
            /** Format: date-time */
            estimatedAtUtc?: string;
            failureReason?: string | null;
            failureMessage?: string | null;
        };
        "eCommerce.ShippingHub.Shipments.ShippingRateDto": {
            /** Format: uuid */
            id?: string;
            /** Format: uuid */
            shippingServiceId?: string;
            providerCode?: string | null;
            providerServiceId?: string | null;
            fromProvinceCode?: string | null;
            toProvinceCode?: string | null;
            /** Format: int32 */
            weightFromGrams?: number;
            /** Format: int32 */
            weightToGrams?: number | null;
            /** Format: double */
            baseFee?: number;
            baseFeeCurrency?: string | null;
            /** Format: double */
            extraFeePerKg?: number | null;
            /** Format: date */
            effectiveFrom?: string;
            /** Format: date */
            effectiveTo?: string | null;
            source?: components["schemas"]["eCommerce.ShippingHub.Carriers.ShippingRateSource"];
            /** Format: date-time */
            syncedAtUtc?: string | null;
        };
        "eCommerce.ShippingHub.Shipments.UpsertCarrierDto": {
            providerCode: string;
            displayName?: string | null;
            isEnabled?: boolean;
            addressModel?: components["schemas"]["eCommerce.ShippingHub.Carriers.CarrierAddressModel"];
        };
        "eCommerce.ShippingHub.Shipments.UpsertStatusMappingDto": {
            providerCode: string;
            providerStatusCode: string;
            internalStatus: components["schemas"]["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
            /** Format: date */
            effectiveFrom: string;
            /** Format: date */
            effectiveTo?: string | null;
            note?: string | null;
            isConfirmedByCarrier?: boolean;
        };
        "eCommerce.ShippingHub.Shipments.VerifyCodAdjustmentDto": {
            otp: string;
        };
        "eCommerce.Signing.Application.HoanTatKyRequest": {
            hashDaKy?: string | null;
            /** Format: uuid */
            chungThuSoId?: string;
            chuKy?: string | null;
            nguoiKy?: string | null;
            /** Format: date-time */
            thoiDiemKy?: string;
        };
        "eCommerce.Signing.Application.SigningCertificateDto": {
            /** Format: uuid */
            id?: string;
            soSerial?: string | null;
            chuSoHuu?: string | null;
            donViPhatHanh?: string | null;
            /** Format: date-time */
            hieuLucTu?: string;
            /** Format: date-time */
            hieuLucDen?: string;
            trangThai?: components["schemas"]["eCommerce.Signing.CertificateStatus"];
        };
        "eCommerce.Signing.Application.SigningRequestDto": {
            /** Format: uuid */
            id?: string;
            maTaiLieu?: string | null;
            hashTaiLieu?: string | null;
            thuatToanBam?: string | null;
            trangThai?: components["schemas"]["eCommerce.Signing.SigningRequestStatus"];
            nguoiKy?: string | null;
            /** Format: date-time */
            thoiDiemKy?: string | null;
        };
        "eCommerce.Signing.Application.TaoChungThuRequest": {
            soSerial?: string | null;
            chuSoHuu?: string | null;
            donViPhatHanh?: string | null;
            /** Format: date-time */
            hieuLucTu?: string;
            /** Format: date-time */
            hieuLucDen?: string;
        };
        "eCommerce.Signing.Application.TaoYeuCauKyRequest": {
            maTaiLieu?: string | null;
            hashTaiLieu?: string | null;
            thuatToanBam?: string | null;
        };
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Signing.CertificateStatus": 0 | 1;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.Signing.SigningRequestStatus": 0 | 1 | 2;
        /**
         * Format: int32
         * @enum {integer}
         */
        "eCommerce.VatMode": 1 | 2;
    };
    responses: never;
    parameters: never;
    requestBodies: never;
    headers: never;
    pathItems: never;
}
export type $defs = Record<string, never>;
export type operations = Record<string, never>;

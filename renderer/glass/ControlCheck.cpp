#include <d3d11.h>
#include <d3dcompiler.h>
#include <wrl/client.h>

#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <cwchar>
#include <stdexcept>
#include <vector>

using Microsoft::WRL::ComPtr;

static void check(HRESULT result)
{
    if (FAILED(result))
    {
        std::fprintf(stderr, "D3D error %08lx\n", static_cast<unsigned long>(result));
        throw std::runtime_error("D3D11 operation failed");
    }
}

static void require(bool condition, char const* message)
{
    if (!condition) throw std::runtime_error(message);
}

static ComPtr<ID3DBlob> compile(char const* entry, char const* target, wchar_t const* original = nullptr)
{
    ComPtr<ID3DBlob> code, errors;
    UINT flags = D3DCOMPILE_ENABLE_STRICTNESS | D3DCOMPILE_OPTIMIZATION_LEVEL3;
    if (!original) flags |= D3DCOMPILE_WARNINGS_ARE_ERRORS;
    HRESULT result = D3DCompileFromFile(original ? original : L"renderer/glass/Control.hlsl",
        nullptr, nullptr, entry, target, flags, 0, &code, &errors);
    if (errors) std::fputs(static_cast<char const*>(errors->GetBufferPointer()), stderr);
    check(result);
    return code;
}

using Pixel = std::array<uint8_t, 4>;
using Pixels = std::vector<Pixel>;

struct Control
{
    ComPtr<ID3D11Device> device;
    ComPtr<ID3D11DeviceContext> context;
    ComPtr<ID3D11VertexShader> vs;
    ComPtr<ID3D11PixelShader> ps, reference;
    ComPtr<ID3D11SamplerState> sampler;
    ComPtr<ID3D11Buffer> constants, referenceConstants;

    Control(D3D_DRIVER_TYPE driver, wchar_t const* original)
    {
        check(D3D11CreateDevice(nullptr, driver, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0,
            D3D11_SDK_VERSION, &device, nullptr, &context));
        auto vertex = compile("VS_Fullscreen", "vs_5_0");
        auto pixel = compile("PS_Control", "ps_5_0");
        check(device->CreateVertexShader(vertex->GetBufferPointer(), vertex->GetBufferSize(), nullptr, &vs));
        check(device->CreatePixelShader(pixel->GetBufferPointer(), pixel->GetBufferSize(), nullptr, &ps));
        D3D11_SAMPLER_DESC desc{};
        desc.Filter = D3D11_FILTER_MIN_MAG_MIP_LINEAR;
        desc.AddressU = desc.AddressV = desc.AddressW = D3D11_TEXTURE_ADDRESS_CLAMP;
        desc.ComparisonFunc = D3D11_COMPARISON_NEVER;
        desc.MaxLOD = D3D11_FLOAT32_MAX;
        check(device->CreateSamplerState(&desc, &sampler));
        D3D11_BUFFER_DESC cb{};
        cb.ByteWidth = 16 * sizeof(float);
        cb.BindFlags = D3D11_BIND_CONSTANT_BUFFER;
        check(device->CreateBuffer(&cb, nullptr, &constants));
        if (original)
        {
            auto shader = compile("PS_Control", "ps_5_0", original);
            check(device->CreatePixelShader(shader->GetBufferPointer(), shader->GetBufferSize(), nullptr, &reference));
            cb.ByteWidth = 32 * sizeof(float);
            check(device->CreateBuffer(&cb, nullptr, &referenceConstants));
        }
        context->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
        context->VSSetShader(vs.Get(), nullptr, 0);
        context->PSSetSamplers(0, 1, sampler.GetAddressOf());
    }

    void test(float scale)
    {
        const UINT w = UINT(160 * scale), h = UINT(80 * scale);
        Pixels source(w*h);
        for (UINT y = 0; y < h; ++y)
            for (UINT x = 0; x < w; ++x)
                source[y*w+x] = { uint8_t(255*x/w), uint8_t(255*y/h), uint8_t((x/5)%2 ? 200 : 60), 255 };
        D3D11_TEXTURE2D_DESC desc{};
        desc.Width = w;
        desc.Height = h;
        desc.MipLevels = desc.ArraySize = desc.SampleDesc.Count = 1;
        desc.Format = DXGI_FORMAT_R8G8B8A8_UNORM;
        desc.BindFlags = D3D11_BIND_SHADER_RESOURCE;
        ComPtr<ID3D11Texture2D> input, output, readback;
        D3D11_SUBRESOURCE_DATA data{source.data(), w * 4, 0};
        check(device->CreateTexture2D(&desc, &data, &input));
        ComPtr<ID3D11ShaderResourceView> srv;
        check(device->CreateShaderResourceView(input.Get(), nullptr, &srv));
        desc.BindFlags = D3D11_BIND_RENDER_TARGET;
        check(device->CreateTexture2D(&desc, nullptr, &output));
        ComPtr<ID3D11RenderTargetView> rtv;
        check(device->CreateRenderTargetView(output.Get(), nullptr, &rtv));
        desc.BindFlags = 0;
        desc.Usage = D3D11_USAGE_STAGING;
        desc.CPUAccessFlags = D3D11_CPU_ACCESS_READ;
        check(device->CreateTexture2D(&desc, nullptr, &readback));
        context->PSSetShaderResources(0, 1, srv.GetAddressOf());
        context->OMSetRenderTargets(1, rtv.GetAddressOf(), nullptr);
        D3D11_VIEWPORT viewport{0, 0, float(w), float(h), 0, 1};
        context->RSSetViewports(1, &viewport);
        auto render = [&](ID3D11PixelShader* shader, ID3D11Buffer* buffer, const float* p) {
            context->PSSetShader(shader, nullptr, 0);
            context->PSSetConstantBuffers(0, 1, &buffer);
            context->UpdateSubresource(buffer, 0, nullptr, p, 0, 0);
            context->Draw(3, 0);
            context->CopyResource(readback.Get(), output.Get());
            Pixels image(w*h);
            D3D11_MAPPED_SUBRESOURCE mapped{};
            check(context->Map(readback.Get(), 0, D3D11_MAP_READ, 0, &mapped));
            for (UINT y = 0; y < h; ++y)
                std::memcpy(&image[y*w], static_cast<uint8_t*>(mapped.pData) + y*mapped.RowPitch, w*4);
            context->Unmap(readback.Get(), 0);
            for (auto c : image)
                require(std::max({c[0],c[1],c[2]}) <= c[3], "output must be premultiplied");
            require(image.front() == Pixel{} && image.back() == Pixel{}, "outside coverage");
            require(image[h/2*w+w/2][3] == 255, "center coverage");
            return image;
        };
        int maxDelta = 0;
        auto draw = [&](float dark, float quality, float refraction, float chromatic, float hover, float curve) {
            const float p[] = {float(w), float(h), w*.5f, h*.5f, 64*scale, 24*scale, w*.5f, h*.5f,
                24*scale, scale, dark, hover, quality, refraction, chromatic, curve};
            auto image = render(ps.Get(), constants.Get(), p);
            if (reference)
            {
                const float sourceParams[] = {
                    24*scale, curve, 0, 0, 0, 0, 0, 0,
                    float(w), float(h), float(w), float(h), 0, 0, w*.5f, h*.5f,
                    64*scale, 24*scale, w*.5f, h*.5f, 24*scale, hover, quality, 0,
                    refraction, chromatic, dark, scale, 1.f/w, 1.f/h, 0, 0
                };
                static_assert(sizeof(sourceParams) == 128 && sizeof(p) == 64);
                auto expected = render(reference.Get(), referenceConstants.Get(), sourceParams);
                for (size_t i = 0; i < image.size(); ++i)
                    for (size_t c = 0; c < 4; ++c)
                        maxDelta = std::max(maxDelta, std::abs(int(image[i][c]) - int(expected[i][c])));
            }
            return image;
        };
        auto dark = draw(1, 2, 26, 3, 0, 0);
        auto light = draw(0, 2, 26, 3, 0, 0);
        auto flat = draw(1, 2, 0, 3, 0, 0);
        auto mono = draw(1, 2, 26, 0, 0, 0);
        auto hover = draw(1, 2, 26, 3, 1, 0);
        auto continuous = draw(1, 2, 26, 3, 0, 1);
        auto eco = draw(1, 0, 26, 3, 0, 0);
        auto balanced = draw(1, 1, 26, 3, 0, 0);
        const auto center = h/2*w+w/2;
        require(light[center][1] > dark[center][1], "theme response");
        require(hover[center][1] > dark[center][1], "pointer sheen");
        require(dark != mono && dark != flat && flat[center] == dark[center], "lens and dispersion");
        require(continuous != dark && eco != balanced && balanced != dark, "curves and quality");
        require(dark[center-UINT(63*scale)][3] == 255 && dark[center-UINT(66*scale)][3] == 0, "DPI boundary");
        if (reference)
        {
            std::printf("Scale %.2f: original PS_Control maximum channel delta %d\n", scale, maxDelta);
            require(maxDelta <= 1, "original control mismatch");
        }
        std::printf("Scale %.2f: 8 synthetic control frames passed\n", scale);
    }
};

int wmain(int argc, wchar_t** argv)
{
    try
    {
        bool warp = argc > 1 && std::wcscmp(argv[1], L"warp") == 0;
        require(argc <= 3 && (argc == 1 || warp || std::wcscmp(argv[1], L"hardware") == 0),
            "Usage: ControlCheck [hardware|warp [original.hlsl]]");
        Control control(warp ? D3D_DRIVER_TYPE_WARP : D3D_DRIVER_TYPE_HARDWARE, argc == 3 ? argv[2] : nullptr);
        for (float scale : {1.f, 1.25f, 1.5f, 2.f}) control.test(scale);
    }
    catch (std::exception const& error)
    {
        std::fprintf(stderr, "%s\n", error.what());
        return 1;
    }
}

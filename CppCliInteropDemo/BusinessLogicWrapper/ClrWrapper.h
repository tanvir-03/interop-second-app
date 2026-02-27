// ClrWrapper.h
#pragma once

#include "DiscountCalculator.h"
#include <msclr/marshal_cppstd.h>

using namespace System;
using namespace System::Runtime::InteropServices;
using namespace msclr::interop;

namespace BusinessLogicWrapper {

    // Managed equivalent of Product struct
    public value struct ManagedProduct {
        int Id;
        String^ Name;
        String^ Description;
        double BasePrice;
        int StockQuantity;
        int CategoryId;

        property double TotalValue {
            double get() { return BasePrice * StockQuantity; }
        }
    };

    public value struct ManagedDiscountResult {
        double OriginalPrice;
        double DiscountedPrice;
        double DiscountAmount;
        double DiscountPercentage;
        String^ AppliedRule;
        double SavingsPercent;

        property double SavingsAmount {
            double get() { return OriginalPrice - DiscountedPrice; }
        }
    };

    // Exception translation
    public ref class BusinessLogicException : public Exception {
    public:
        BusinessLogicException(String^ message) : Exception(message) {}
        BusinessLogicException(String^ message, Exception^ inner)
            : Exception(message, inner) {
        }
    };

    public ref class DiscountCalculatorWrapper : public IDisposable {
    private:
        BusinessLogic::DiscountCalculator* nativeCalculator_;
        bool disposed_;

        // Helper to convert managed string to native
        std::string MarshalString(String^ managed) {
            if (managed == nullptr) return std::string();
            marshal_context^ context = gcnew marshal_context();
            std::string result = context->marshal_as<std::string>(managed);
            delete context; // Clean up context
            return result;
        }

    public:
        DiscountCalculatorWrapper() {
            nativeCalculator_ = BusinessLogic::CreateCalculator();
            if (nativeCalculator_ == nullptr) {
                throw gcnew OutOfMemoryException("Failed to create native calculator");
            }
            disposed_ = false;
        }

        ~DiscountCalculatorWrapper() {
            this->!DiscountCalculatorWrapper();
        }

        !DiscountCalculatorWrapper() {
            if (!disposed_ && nativeCalculator_ != nullptr) {
                BusinessLogic::DestroyCalculator(nativeCalculator_);
                nativeCalculator_ = nullptr;
                disposed_ = true;
            }
        }

        void Dispose() {
            this->~DiscountCalculatorWrapper();
            GC::SuppressFinalize(this);
        }

        // Main business method with full marshaling
        ManagedDiscountResult CalculateDiscount(
            ManagedProduct product,
            int quantity,
            bool isLoyaltyCustomer) {

            if (disposed_) {
                throw gcnew ObjectDisposedException("DiscountCalculatorWrapper");
            }

            try {
                // Marshal strings to native
                std::string nativeName = MarshalString(product.Name);
                std::string nativeDesc = MarshalString(product.Description);

                // Create native product
                BusinessLogic::Product nativeProduct;
                nativeProduct.Id = product.Id;
                nativeProduct.Name = nativeName;
                nativeProduct.Description = nativeDesc;
                nativeProduct.BasePrice = product.BasePrice;
                nativeProduct.StockQuantity = product.StockQuantity;
                nativeProduct.CategoryId = product.CategoryId;

                // Get current month for seasonal calculations
                DateTime now = DateTime::Now;

                // Call native logic
                auto result = nativeCalculator_->CalculateDiscount(
                    nativeProduct, quantity, isLoyaltyCustomer, now.Month);

                // Marshal back to managed
                ManagedDiscountResult managedResult;
                managedResult.OriginalPrice = result.OriginalPrice;
                managedResult.DiscountedPrice = result.DiscountedPrice;
                managedResult.DiscountAmount = result.DiscountAmount;
                managedResult.DiscountPercentage = result.DiscountPercentage;
                managedResult.AppliedRule = gcnew String(result.AppliedRule.c_str());
                managedResult.SavingsPercent =
                    (result.OriginalPrice > 0) ?
                    ((result.OriginalPrice - result.DiscountedPrice) / result.OriginalPrice * 100.0)
                    : 0.0;

                return managedResult;

            }
            catch (const std::exception& ex) {
                throw gcnew BusinessLogicException(
                    gcnew String(ex.what()));
            }
            catch (...) {
                throw gcnew BusinessLogicException("Unknown error in native code");
            }
        }

        // Quick calculation without full product setup
        double CalculateQuickDiscount(
            double basePrice,
            int quantity,
            bool isLoyalty) {

            if (disposed_) throw gcnew ObjectDisposedException("DiscountCalculatorWrapper");

            ManagedProduct prod;
            prod.Id = 1;
            prod.Name = "QuickCalc";
            prod.BasePrice = basePrice;
            prod.StockQuantity = 100;

            auto result = CalculateDiscount(prod, quantity, isLoyalty);
            return result.DiscountedPrice;
        }

        // Configuration methods
        void SetBulkThreshold(double threshold) {
            if (disposed_) throw gcnew ObjectDisposedException("DiscountCalculatorWrapper");
            nativeCalculator_->SetBulkThreshold(threshold);
        }

        void SetBulkDiscountRate(double rate) {
            if (disposed_) throw gcnew ObjectDisposedException("DiscountCalculatorWrapper");
            nativeCalculator_->SetBulkDiscountRate(rate);
        }

        // Validation
        bool ValidateProduct(ManagedProduct product) {
            try {
                std::string nativeName = MarshalString(product.Name);
                BusinessLogic::Product nativeProduct;
                nativeProduct.Id = product.Id;
                nativeProduct.Name = nativeName;
                nativeProduct.BasePrice = product.BasePrice;
                nativeProduct.StockQuantity = product.StockQuantity;
                nativeProduct.CategoryId = product.CategoryId;

                return nativeCalculator_->ValidateProduct(nativeProduct);
            }
            catch (...) {
                return false;
            }
        }

        // Batch processing - demonstrates array marshaling
        array<ManagedDiscountResult>^ CalculateDiscountBatch(
            array<ManagedProduct>^ products,
            array<int>^ quantities,
            bool isLoyaltyCustomer) {

            if (products == nullptr || quantities == nullptr)
                throw gcnew ArgumentNullException();
            if (products->Length != quantities->Length)
                throw gcnew ArgumentException("Array length mismatch");

            array<ManagedDiscountResult>^ results =
                gcnew array<ManagedDiscountResult>(products->Length);

            for (int i = 0; i < products->Length; i++) {
                results[i] = CalculateDiscount(products[i], quantities[i], isLoyaltyCustomer);
            }

            return results;
        }
    };

    // Product Repository for CRUD operations
    public ref class ProductRepository {
    private:
        System::Collections::Generic::List<ManagedProduct>^ products_;
        int nextId_;

    public:
        ProductRepository() {
            products_ = gcnew System::Collections::Generic::List<ManagedProduct>();
            nextId_ = 1;
        }

        // CREATE
        ManagedProduct AddProduct(String^ name, String^ description,
            double basePrice, int stock, int category) {
            if (String::IsNullOrWhiteSpace(name))
                throw gcnew ArgumentException("Product name required");
            if (basePrice <= 0)
                throw gcnew ArgumentException("Price must be positive");

            ManagedProduct prod;
            prod.Id = nextId_++;
            prod.Name = name;
            prod.Description = description;
            prod.BasePrice = basePrice;
            prod.StockQuantity = stock;
            prod.CategoryId = category;

            products_->Add(prod);
            return prod;
        }

        // READ
        ManagedProduct GetProduct(int id) {
            for each (auto prod in products_) {
                if (prod.Id == id) return prod;
            }
            throw gcnew KeyNotFoundException("Product not found");
        }

        array<ManagedProduct>^ GetAllProducts() {
            return products_->ToArray();
        }

        // UPDATE
        void UpdateProduct(ManagedProduct product) {
            for (int i = 0; i < products_->Count; i++) {
                if (products_[i].Id == product.Id) {
                    products_[i] = product;
                    return;
                }
            }
            throw gcnew KeyNotFoundException("Product not found");
        }

        // DELETE
        void DeleteProduct(int id) {
            for (int i = 0; i < products_->Count; i++) {
                if (products_[i].Id == id) {
                    products_->RemoveAt(i);
                    return;
                }
            }
            throw gcnew KeyNotFoundException("Product not found");
        }

        property int Count {
            int get() { return products_->Count; }
        }
    };

} // namespace BusinessLogicWrapper
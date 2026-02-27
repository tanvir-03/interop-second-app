#pragma once
#include <string>
#include <vector>
#include <stdexcept>

#ifdef DISCOUNTCALC_EXPORTS
#define DISCOUNT_API __declspec(dllexport)
#else
#define DISCOUNT_API __declspec(dllimport)
#endif

namespace BusinessLogic {

    struct Product {
        int Id;
        std::string Name;
        std::string Description;
        double BasePrice;
        int StockQuantity;
        int CategoryId;
    };

    struct DiscountResult {
        double OriginalPrice;
        double DiscountedPrice;
        double DiscountAmount;
        double DiscountPercentage;
        std::string AppliedRule;
    };

    class DISCOUNT_API DiscountCalculator {
    private:
        double bulkThreshold_;
        double bulkDiscountRate_;
        double seasonalMultiplier_;
        double loyaltyDiscountRate_;
        double maxDiscountCap_;

    public:
        DiscountCalculator();
        ~DiscountCalculator();

        // Core calculation logic
        DiscountResult CalculateDiscount(const Product& product, int quantity,
            bool isLoyaltyCustomer, int currentMonth);

        double CalculateBulkDiscount(int quantity, double unitPrice);
        double CalculateSeasonalDiscount(int month, double price);
        double CalculateLoyaltyDiscount(bool isLoyalty, double price);

        // Validation
        bool ValidateProduct(const Product& product);

        // Configuration
        void SetBulkThreshold(double threshold);
        void SetBulkDiscountRate(double rate);
        void SetSeasonalMultiplier(int month, double multiplier);
    };

    // Factory function for clean C interface
    extern "C" {
        DISCOUNT_API DiscountCalculator* CreateCalculator();
        DISCOUNT_API void DestroyCalculator(DiscountCalculator* calc);
        DISCOUNT_API DiscountResult CalculateProductDiscount(
            DiscountCalculator* calc,
            int id, const char* name, const char* desc,
            double basePrice, int stock, int categoryId,
            int quantity, bool isLoyalty, int month,
            double* outOriginal, double* outDiscounted,
            double* outAmount, double* outPercent,
            char* outRule, int ruleBufferSize
        );
    }

} // namespace BusinessLogic